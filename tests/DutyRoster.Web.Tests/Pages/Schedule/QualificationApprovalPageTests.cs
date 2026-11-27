using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests the approval with missing qualifications and the setting "allow missing qualifications" in the week view
/// (US-18).
/// </summary>
public sealed partial class QualificationApprovalPageTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";
    private const string Week49 = "/Schedule/2026/49";

    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeek_MissingQualificationNotAllowed_ShowsDisabledApprovalWithQualificationNames()
    {
        using var client = _application.CreateClient();
        await PrepareWeekWithMissingQualificationAsync(client);

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("type=\"button\" disabled>Freigeben</button>", html, StringComparison.Ordinal);
        Assert.Contains("Freigabe nicht möglich: Es fehlen Qualifikationen (Notfall).", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Regelverstöße oder Rufdienstlücken (siehe Übersicht)", html, StringComparison.Ordinal);
        Assert.DoesNotMatch(CheckedSettingPattern(), html);
    }

    [Fact]
    public async Task PostApprove_MissingQualificationNotAllowed_ShowsGermanReasonAndStaysNotApproved()
    {
        using var client = _application.CreateClient();
        await PrepareWeekWithMissingQualificationAsync(client);

        using var response = await PostHandlerAsync(client, Week48, "Approve", []);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("weil Qualifikationen fehlen", html, StringComparison.Ordinal);
        Assert.Contains("data-approval-status=\"not-approved\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAllowQualificationShortfall_Checked_ShowsCheckedSettingAndAllowsApproval()
    {
        using var client = _application.CreateClient();
        await PrepareWeekWithMissingQualificationAsync(client);

        (await SetAllowedAsync(client, Week48, true)).Dispose();
        var beforeApproval = await TestApplication.GetHtmlAsync(client, Week48);
        (await PostHandlerAsync(client, Week48, "Approve", [])).Dispose();

        Assert.Matches(CheckedSettingPattern(), beforeApproval);
        Assert.DoesNotContain("Es fehlen Qualifikationen", beforeApproval, StringComparison.Ordinal);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("data-approval-status=\"approved\"", html, StringComparison.Ordinal);
        Assert.Contains("Qualifikation fehlt: Notfall 0 von 1", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAllowQualificationShortfall_ClearedOnApprovedPlan_RevokesApproval()
    {
        using var client = _application.CreateClient();
        await PrepareWeekWithMissingQualificationAsync(client);
        (await SetAllowedAsync(client, Week48, true)).Dispose();
        (await PostHandlerAsync(client, Week48, "Approve", [])).Dispose();

        (await SetAllowedAsync(client, Week48, false)).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("data-approval-status=\"not-approved\"", html, StringComparison.Ordinal);
        Assert.DoesNotMatch(CheckedSettingPattern(), html);
    }

    [Fact]
    public async Task PostAllowQualificationShortfall_Checked_AppliesToThisWeekOnly()
    {
        using var client = _application.CreateClient();

        (await SetAllowedAsync(client, Week48, true)).Dispose();

        Assert.Matches(CheckedSettingPattern(), await TestApplication.GetHtmlAsync(client, Week48));
        Assert.DoesNotMatch(CheckedSettingPattern(), await TestApplication.GetHtmlAsync(client, Week49));
    }

    [Fact]
    public async Task GetWeek_OnCallGapsWithAllowedMissingQualification_StaysBlockedByViolations()
    {
        using var client = _application.CreateClient();
        var emergency = await CreateQualificationAsync(client, "Notfall");
        await CreateShiftTypeAsync(client, emergency);
        (await SetAllowedAsync(client, Week48, true)).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("type=\"button\" disabled>Freigeben</button>", html, StringComparison.Ordinal);
        Assert.Contains("Freigabe nicht möglich: Der Plan enthält Regelverstöße oder Rufdienstlücken", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Es fehlen Qualifikationen", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAllowQualificationShortfall_InvalidWeek_ShowsGermanError()
    {
        using var client = _application.CreateClient();

        using var response = await PostHandlerAsync(client, "/Schedule/2026/54", "AllowQualificationShortfall", new() { ["allowed"] = "true" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, response.Headers.Location!.OriginalString);
        Assert.Contains("Diese Kalenderwoche gibt es nicht.", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    /// <summary>
    /// Covers the on-call duty of week 48 and creates an early shift that requires one person with "Notfall",
    /// so that the only finding of the week is the missing qualification.
    /// </summary>
    private static async Task PrepareWeekWithMissingQualificationAsync(HttpClient client)
    {
        var emergency = await CreateQualificationAsync(client, "Notfall");
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        foreach (var day in Enumerable.Range(23, 7))
        {
            (await PostHandlerAsync(client, Week48, "AssignOnCall", new() { ["employeeId"] = annaId, ["date"] = $"2026-11-{day}" })).Dispose();
        }

        await CreateShiftTypeAsync(client, emergency);
    }

    private static async Task<string> CreateQualificationAsync(HttpClient client, string name)
    {
        (await TestApplication.PostFormAsync(
            client, "/Qualifications/Create", new Dictionary<string, string> { ["Name"] = name })).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, "/Qualifications");
        var row = list[list.IndexOf($"<td>{name}</td>", StringComparison.Ordinal)..];
        return QualificationEditLinkPattern().Match(row).Groups["id"].Value;
    }

    private static async Task CreateShiftTypeAsync(HttpClient client, string qualificationId) =>
        (await TestApplication.PostFormAsync(client, "/ShiftTypes/Create", new Dictionary<string, string>
        {
            ["Name"] = "Frühdienst",
            ["Start"] = "06:00",
            ["End"] = "14:00",
            ["RequiredStaff"] = 1.ToString(CultureInfo.InvariantCulture),
            ["Requirements[0].QualificationId"] = qualificationId,
            ["Requirements[0].IsRequired"] = "true",
            ["Requirements[0].MinimumCount"] = "1",
        })).Dispose();

    /// <summary>
    /// Posts the setting form like a browser: a checked box sends "true" before the hidden "false".
    /// </summary>
    private static async Task<HttpResponseMessage> SetAllowedAsync(HttpClient client, string weekPath, bool allowed)
    {
        var page = await client.GetStringAsync(new Uri(weekPath, UriKind.Relative), Token);
        var fields = new List<KeyValuePair<string, string>>
        {
            new("__RequestVerificationToken", AntiforgeryTokenPattern().Match(page).Groups["token"].Value),
        };
        if (allowed)
        {
            fields.Add(new("allowed", "true"));
        }

        fields.Add(new("allowed", "false"));
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(new Uri($"{weekPath}?handler=AllowQualificationShortfall", UriKind.Relative), content, Token);
    }

    private static async Task<HttpResponseMessage> PostHandlerAsync(
        HttpClient client, string weekPath, string handler, Dictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(new Uri(Week48, UriKind.Relative), Token);
        fields["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(page).Groups["token"].Value;
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(new Uri($"{weekPath}?handler={handler}", UriKind.Relative), content, Token);
    }

    [GeneratedRegex("name=\"allowed\" value=\"true\"\\s+checked=\"checked\"")]
    private static partial Regex CheckedSettingPattern();

    [GeneratedRegex("href=\"/Qualifications/Edit/(?<id>[^\"]+)\"")]
    private static partial Regex QualificationEditLinkPattern();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
