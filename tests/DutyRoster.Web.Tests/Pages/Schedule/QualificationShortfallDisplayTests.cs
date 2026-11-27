using System.Globalization;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests the display of missing qualifications in the week view (US-17).
/// </summary>
public sealed partial class QualificationShortfallDisplayTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";
    private const string Wednesday = "2026-11-25";

    private readonly TestApplication _application = new();

    [Fact]
    public async Task GetWeek_OneOfTwoQualifiedAssigned_ShowsMissingQualificationAsWarning()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        var shiftTypeId = await CreateShiftTypeAsync(client, requiredStaff: 2, (emergency, 2));
        var annaId = await CreateEmployeeAsync(client, "Anna Berger", emergency);
        var paulId = await CreateEmployeeAsync(client, "Paul Otto");
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, Wednesday)).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, paulId, shiftTypeId, Wednesday)).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var cell = WeekPageTests.Cell(html, shiftTypeId, Wednesday);
        Assert.Contains("badge-warning", cell, StringComparison.Ordinal);
        Assert.Contains("▽ Qualifikation fehlt: Notfall 1 von 2", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("Unterbesetzt", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("⚠", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_SeveralQualificationsMissing_ShowsOneBundledWarningSortedByName()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        var doctor = await CreateQualificationAsync(client, "Arzt");
        var shiftTypeId = await CreateShiftTypeAsync(client, requiredStaff: 3, (emergency, 2), (doctor, 1));

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var cell = WeekPageTests.Cell(html, shiftTypeId, Wednesday);
        Assert.Single(QualificationWarningPattern().Matches(cell));
        Assert.Contains("Qualifikation fehlt: Arzt 0 von 1, Notfall 0 von 2", cell, StringComparison.Ordinal);
        Assert.Contains("Unterbesetzt: 0 von 3", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_PersonWithBothQualifications_ShowsNoMissingQualification()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        var doctor = await CreateQualificationAsync(client, "Arzt");
        var shiftTypeId = await CreateShiftTypeAsync(client, requiredStaff: 1, (emergency, 1), (doctor, 1));
        var paulId = await CreateEmployeeAsync(client, "Paul Otto", emergency, doctor);
        (await WeekPageTests.AssignAsync(client, Week48, paulId, shiftTypeId, Wednesday)).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var cell = WeekPageTests.Cell(html, shiftTypeId, Wednesday);
        Assert.DoesNotContain("data-qualification-shortfall", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("badge-warning", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_MissingQualification_IsNotListedInViolationSummary()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        await CreateShiftTypeAsync(client, requiredStaff: 1, (emergency, 1));

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        // Only the seven on-call gaps are violations; the missing qualifications are not.
        Assert.Contains("Regelverstöße in dieser Woche: 7", html, StringComparison.Ordinal);
        var summary = html[html.IndexOf("data-violation-summary", StringComparison.Ordinal)..];
        Assert.DoesNotContain("Notfall", summary[..summary.IndexOf("</section>", StringComparison.Ordinal)], StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_EmployeeGetsQualification_WarningDisappearsWithoutFurtherAction()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        var shiftTypeId = await CreateShiftTypeAsync(client, requiredStaff: 1, (emergency, 1));
        var annaId = await CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, annaId, shiftTypeId, Wednesday)).Dispose();
        Assert.Contains(
            "Qualifikation fehlt",
            WeekPageTests.Cell(await TestApplication.GetHtmlAsync(client, Week48), shiftTypeId, Wednesday),
            StringComparison.Ordinal);

        await SetQualificationsAsync(client, annaId, "Anna Berger", emergency);

        var cell = WeekPageTests.Cell(await TestApplication.GetHtmlAsync(client, Week48), shiftTypeId, Wednesday);
        Assert.DoesNotContain("Qualifikation fehlt", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_OnCallRow_ShowsNoMissingQualification()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        await CreateShiftTypeAsync(client, requiredStaff: 1, (emergency, 1));

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Equal(7, QualificationWarningPattern().Count(html));
    }

    public void Dispose() => _application.Dispose();

    private static async Task<string> CreateQualificationAsync(HttpClient client, string name)
    {
        (await TestApplication.PostFormAsync(
            client, "/Qualifications/Create", new Dictionary<string, string> { ["Name"] = name })).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        var row = list[list.IndexOf($"<td>{name}</td>", StringComparison.Ordinal)..];
        return QualificationEditLinkPattern().Match(row).Groups["id"].Value;
    }

    private static async Task<string> CreateShiftTypeAsync(
        HttpClient client, int requiredStaff, params (string QualificationId, int MinimumCount)[] requirements)
    {
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var fields = new Dictionary<string, string>
        {
            ["Name"] = "Frühdienst",
            ["Start"] = "06:00",
            ["End"] = "14:00",
            ["RequiredStaff"] = requiredStaff.ToString(CultureInfo.InvariantCulture),
        };
        for (var index = 0; index < requirements.Length; index++)
        {
            fields[$"Requirements[{index}].QualificationId"] = requirements[index].QualificationId;
            fields[$"Requirements[{index}].IsRequired"] = "true";
            fields[$"Requirements[{index}].MinimumCount"] = requirements[index].MinimumCount.ToString(CultureInfo.InvariantCulture);
        }

        (await TestApplication.PostFormAsync(client, $"/ShiftTypes/Edit/{shiftTypeId}", fields)).Dispose();
        return shiftTypeId;
    }

    private static async Task<string> CreateEmployeeAsync(HttpClient client, string name, params string[] qualificationIds)
    {
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, name);
        if (qualificationIds.Length > 0)
        {
            await SetQualificationsAsync(client, employeeId, name, qualificationIds);
        }

        return employeeId;
    }

    /// <summary>
    /// Posts the employee edit form; several qualification ids need repeated fields, which a dictionary cannot hold.
    /// </summary>
    private static async Task SetQualificationsAsync(HttpClient client, string employeeId, string name, params string[] qualificationIds)
    {
        var path = $"/Employees/Edit/{employeeId}";
        var form = await client.GetStringAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        var token = AntiforgeryTokenPattern().Match(form).Groups["token"].Value;
        var fields = new List<KeyValuePair<string, string>>
        {
            new("Name", name),
            new("__RequestVerificationToken", token),
        };
        fields.AddRange(qualificationIds.Select(id => new KeyValuePair<string, string>("QualificationIds", id)));
        using var content = new FormUrlEncodedContent(fields);
        (await client.PostAsync(new Uri(path, UriKind.Relative), content, TestContext.Current.CancellationToken)).Dispose();
    }

    [GeneratedRegex("data-qualification-shortfall")]
    private static partial Regex QualificationWarningPattern();

    [GeneratedRegex("href=\"/Qualifications/Edit/(?<id>[^\"]+)\"")]
    private static partial Regex QualificationEditLinkPattern();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
