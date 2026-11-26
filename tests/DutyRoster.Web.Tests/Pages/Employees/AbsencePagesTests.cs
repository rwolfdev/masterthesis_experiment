using System.Net;
using System.Text.RegularExpressions;
using DutyRoster.Web.Tests.Pages.Schedule;

namespace DutyRoster.Web.Tests.Pages.Employees;

public sealed partial class AbsencePagesTests : IDisposable
{
    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetEmployeeList_WithEmployee_LinksToAbsencesOfEmployee()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        var html = await TestApplication.GetHtmlAsync(client, "/Employees");

        Assert.Contains($"href=\"/Employees/{employeeId}/Absences\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetIndex_NoAbsences_ShowsEmployeeNameEmptyListAndCreateLink()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        var html = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");

        Assert.Contains("Abwesenheiten – Anna Berger", html, StringComparison.Ordinal);
        Assert.Contains("Für diese Person sind keine Abwesenheiten erfasst.", html, StringComparison.Ordinal);
        Assert.Contains($"href=\"/Employees/{employeeId}/Absences/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetIndex_UnknownEmployee_ReturnsNotFound()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri($"/Employees/{Guid.NewGuid()}/Absences", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("Vacation", "Urlaub")]
    [InlineData("Sickness", "Krankheit")]
    [InlineData("Other", "Sonstiges")]
    public async Task PostCreate_ValidValues_RedirectsToListShowingAbsence(string kind, string kindText)
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        using var response = await CreateAsync(client, employeeId, "2026-11-23", "2026-12-04", kind);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"/Employees/{employeeId}/Absences", response.Headers.Location?.OriginalString);
        var html = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");
        Assert.Matches(RowRegex("23.11.2026", "04.12.2026", kindText), html);
    }

    [Theory]
    [InlineData("2026-11-27", "2026-11-23", "Vacation", "Der letzte Tag darf nicht vor dem ersten Tag liegen.")]
    [InlineData("2026-11-23", "2026-11-27", "", "Bitte wählen Sie die Art der Abwesenheit aus.")]
    [InlineData("2026-11-23", "2026-11-27", "Holiday", "Bitte wählen Sie die Art der Abwesenheit aus.")]
    [InlineData("", "2026-11-27", "Vacation", "Bitte geben Sie den ersten Tag der Abwesenheit ein.")]
    [InlineData("2026-11-23", "", "Vacation", "Bitte geben Sie den letzten Tag der Abwesenheit ein.")]
    [InlineData("kein Datum", "2026-11-27", "Vacation", "Bitte geben Sie den ersten Tag der Abwesenheit ein.")]
    public async Task PostCreate_InvalidInput_ShowsGermanErrorAndStoresNothing(
        string from, string to, string kind, string expectedMessage)
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        using var response = await CreateAsync(client, employeeId, from, to, kind);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApplication.ReadHtmlAsync(response);
        Assert.Contains(expectedMessage, html, StringComparison.Ordinal);
        Assert.DoesNotContain("is not valid", html, StringComparison.Ordinal);
        var list = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");
        Assert.Contains("Für diese Person sind keine Abwesenheiten erfasst.", list, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetEdit_ExistingAbsence_ShowsCurrentValues()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var editPath = await CreateAndGetEditPathAsync(client, employeeId, "2026-11-23", "2026-11-27", "Sickness");

        var html = await TestApplication.GetHtmlAsync(client, editPath);

        Assert.Contains("value=\"2026-11-23\"", html, StringComparison.Ordinal);
        Assert.Contains("value=\"2026-11-27\"", html, StringComparison.Ordinal);
        Assert.Matches("<option selected=\"selected\" value=\"Sickness\">|<option value=\"Sickness\" selected=\"selected\">", html);
    }

    [Fact]
    public async Task PostEdit_NewValues_ListShowsChangedAbsence()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var editPath = await CreateAndGetEditPathAsync(client, employeeId, "2026-11-23", "2026-11-27", "Vacation");

        using var response = await PostFormAsync(client, editPath, "2026-11-24", "2026-11-25", "Other");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");
        Assert.Matches(RowRegex("24.11.2026", "25.11.2026", "Sonstiges"), html);
        Assert.DoesNotContain("23.11.2026", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostEdit_ToBeforeFrom_ShowsGermanErrorAndKeepsAbsence()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var editPath = await CreateAndGetEditPathAsync(client, employeeId, "2026-11-23", "2026-11-27", "Vacation");

        using var response = await PostFormAsync(client, editPath, "2026-11-27", "2026-11-23", "Vacation");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(
            "Der letzte Tag darf nicht vor dem ersten Tag liegen.",
            await TestApplication.ReadHtmlAsync(response),
            StringComparison.Ordinal);
        var html = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");
        Assert.Matches(RowRegex("23.11.2026", "27.11.2026", "Urlaub"), html);
    }

    [Fact]
    public async Task GetEdit_AbsenceViaOtherEmployee_ReturnsNotFound()
    {
        using var client = _application.CreateClient();
        var anna = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paul = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");
        var editPath = await CreateAndGetEditPathAsync(client, anna, "2026-11-23", "2026-11-27", "Vacation");

        using var response = await client.GetAsync(
            new Uri(editPath.Replace(anna, paul, StringComparison.Ordinal), UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PostDelete_ExistingAbsence_IsNoLongerListed()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await CreateAsync(client, employeeId, "2026-11-23", "2026-11-27", "Vacation")).Dispose();
        var listPath = $"/Employees/{employeeId}/Absences";
        var list = await client.GetStringAsync(new Uri(listPath, UriKind.Relative), Token);
        var absenceId = AbsenceIdPattern().Match(list).Groups["id"].Value;
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["absenceId"] = absenceId,
            ["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(list).Groups["token"].Value,
        });

        using var response = await client.PostAsync(new Uri($"{listPath}?handler=Delete", UriKind.Relative), content, Token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, listPath);
        Assert.Contains("Für diese Person sind keine Abwesenheiten erfasst.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_AbsenceAcrossWeekBoundary_MarksEmployeeOnAffectedDaysOfEachWeek()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        (await CreateAsync(client, employeeId, "2026-11-28", "2026-12-01", "Vacation")).Dispose();

        var week48 = await TestApplication.GetHtmlAsync(client, "/Schedule/2026/48");
        Assert.Contains("<div>Rufdienst</div>", week48, StringComparison.Ordinal);
        Assert.Contains(">Abwesend</th>", week48, StringComparison.Ordinal);
        Assert.DoesNotContain("Anna Berger", AbsenceCell(week48, "2026-11-27"), StringComparison.Ordinal);
        Assert.Contains("<span>Anna Berger</span>", AbsenceCell(week48, "2026-11-28"), StringComparison.Ordinal);
        Assert.Contains("Urlaub", AbsenceCell(week48, "2026-11-29"), StringComparison.Ordinal);
        var week49 = await TestApplication.GetHtmlAsync(client, "/Schedule/2026/49");
        Assert.Contains("<span>Anna Berger</span>", AbsenceCell(week49, "2026-12-01"), StringComparison.Ordinal);
        Assert.DoesNotContain("Anna Berger", AbsenceCell(week49, "2026-12-02"), StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, string employeeId, string from, string to, string kind) =>
        PostFormAsync(client, $"/Employees/{employeeId}/Absences/Create", from, to, kind);

    private static Task<HttpResponseMessage> PostFormAsync(HttpClient client, string path, string from, string to, string kind) =>
        TestApplication.PostFormAsync(client, path, new Dictionary<string, string>
        {
            ["From"] = from,
            ["To"] = to,
            ["Kind"] = kind,
        });

    private static async Task<string> CreateAndGetEditPathAsync(
        HttpClient client, string employeeId, string from, string to, string kind)
    {
        (await CreateAsync(client, employeeId, from, to, kind)).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, $"/Employees/{employeeId}/Absences");
        return EditLinkPattern().Match(list).Groups["path"].Value;
    }

    private static string AbsenceCell(string html, string date)
    {
        var start = html.IndexOf($"data-absence-date=\"{date}\"", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No absence cell on {date}.");
        return html[start..html.IndexOf("</td>", start, StringComparison.Ordinal)];
    }

    private static string RowRegex(string from, string to, string kindText) =>
        $"<td>{Regex.Escape(from)}</td>\\s*<td>{Regex.Escape(to)}</td>\\s*<td>{Regex.Escape(kindText)}</td>";

    [GeneratedRegex("href=\"(?<path>/Employees/[^\"]+/Absences/Edit/[^\"]+)\"")]
    private static partial Regex EditLinkPattern();

    [GeneratedRegex("name=\"absenceId\" value=\"(?<id>[^\"]+)\"")]
    private static partial Regex AbsenceIdPattern();

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
