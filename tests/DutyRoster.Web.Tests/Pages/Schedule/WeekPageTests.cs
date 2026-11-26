using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

public sealed partial class WeekPageTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeek_ValidWeek_ShowsWeekWithDatesFromMondayToSunday()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Dienstplan KW 48/2026", html, StringComparison.Ordinal);
        Assert.Contains("23.11.2026 – 29.11.2026", html, StringComparison.Ordinal);
        string[] days = ["Mo 23.11.", "Di 24.11.", "Mi 25.11.", "Do 26.11.", "Fr 27.11.", "Sa 28.11.", "So 29.11."];
        var positions = days.Select(day => html.IndexOf($"<th>{day}</th>", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task GetWeek_ValidWeek_LinksToPreviousNextAndCurrentWeek()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("href=\"/Schedule/2026/47\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Schedule/2026/49\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Schedule\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_LastWeekOfYear_LinksToFirstWeekOfNextYear()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, "/Schedule/2026/53");

        Assert.Contains("28.12.2026 – 03.01.2027", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Schedule/2027/1\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetSchedule_WeekSelection_RedirectsToSelectedWeek()
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri("/Schedule?year=2027&week=5", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Schedule/2027/5", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("/Schedule?year=2025&week=53")]
    [InlineData("/Schedule/2026/60")]
    [InlineData("/Schedule?year=2026&week=")]
    public async Task GetSchedule_NonExistingWeek_ShowsGermanError(string path)
    {
        using var client = _application.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Diese Kalenderwoche gibt es nicht.", await TestApplication.ReadHtmlAsync(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_NoShiftTypes_ShowsHintToCreateShiftType()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Es sind noch keine Schichttypen vorhanden.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/ShiftTypes/Create\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_ShiftTypes_ShowsRowPerWorkShiftWithoutOnCall()
    {
        using var client = _application.CreateClient();
        await CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Frühdienst", html, StringComparison.Ordinal);
        Assert.Contains("06:00–14:00", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-shift=\"00000000-0000-0000-0000-00000000ca11\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssign_EmployeeToShift_RedirectsToWeekShowingAssignmentOnThatDay()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await CreateEmployeeAsync(client, "Anna Berger");

        using var response = await AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Week48, response.Headers.Location?.OriginalString);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("<span>Anna Berger</span>", Cell(html, shiftTypeId, "2026-11-25"), StringComparison.Ordinal);
        Assert.DoesNotContain("<span>Anna Berger</span>", Cell(html, shiftTypeId, "2026-11-24"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssign_SundayShiftOverMidnight_ShownOnSundayOfThisWeekOnly()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Nachtdienst", "22:00", "06:00");
        var employeeId = await CreateEmployeeAsync(client, "Anna Berger");

        (await AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-29")).Dispose();

        var thisWeek = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("über Mitternacht", thisWeek, StringComparison.Ordinal);
        Assert.Contains("<span>Anna Berger</span>", Cell(thisWeek, shiftTypeId, "2026-11-29"), StringComparison.Ordinal);
        var nextWeek = await TestApplication.GetHtmlAsync(client, "/Schedule/2026/49");
        Assert.DoesNotContain("<span>Anna Berger</span>", Cell(nextWeek, shiftTypeId, "2026-11-30"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRemove_ExistingAssignment_IsNoLongerShown()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await CreateEmployeeAsync(client, "Anna Berger");
        (await AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();
        var assignmentId = AssignmentIdPattern().Match(await TestApplication.GetHtmlAsync(client, Week48)).Groups["id"].Value;

        using var response = await PostHandlerAsync(client, Week48, "Remove", new() { ["assignmentId"] = assignmentId });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.DoesNotContain("Anna Berger</span>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRemove_UnknownAssignment_ShowsGermanErrorOnce()
    {
        using var client = _application.CreateClient();
        await CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        await CreateEmployeeAsync(client, "Anna Berger");

        using var response = await PostHandlerAsync(client, Week48, "Remove", new() { ["assignmentId"] = Guid.NewGuid().ToString() });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("Die Zuweisung wurde nicht gefunden.", html, StringComparison.Ordinal);
        var again = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.DoesNotContain("Die Zuweisung wurde nicht gefunden.", again, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssign_OnCall_ShowsGermanErrorAndAssignsNothing()
    {
        using var client = _application.CreateClient();
        await CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await CreateEmployeeAsync(client, "Anna Berger");

        (await AssignAsync(client, Week48, employeeId, "00000000-0000-0000-0000-00000000ca11", "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("Bitte wählen Sie eine Arbeitsschicht aus.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Anna Berger</span>", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    internal static async Task<string> CreateShiftTypeAsync(HttpClient client, string name, string start, string end)
    {
        (await TestApplication.PostFormAsync(client, "/ShiftTypes/Create", new Dictionary<string, string>
        {
            ["Name"] = name,
            ["Start"] = start,
            ["End"] = end,
            ["RequiredStaff"] = "1",
        })).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, "/ShiftTypes");
        var row = list[list.IndexOf($"<td>{name}</td>", StringComparison.Ordinal)..];
        return ShiftTypeEditLinkPattern().Match(row).Groups["id"].Value;
    }

    internal static async Task<string> CreateEmployeeAsync(HttpClient client, string name)
    {
        (await TestApplication.PostFormAsync(
            client, "/Employees/Create", new Dictionary<string, string> { ["Name"] = name })).Dispose();
        var list = await TestApplication.GetHtmlAsync(client, "/Employees");
        var row = list[list.IndexOf($"<td>{name}</td>", StringComparison.Ordinal)..];
        return EmployeeEditLinkPattern().Match(row).Groups["id"].Value;
    }

    internal static Task<HttpResponseMessage> AssignAsync(
        HttpClient client, string weekPath, string employeeId, string shiftTypeId, string date) =>
        PostHandlerAsync(client, weekPath, "Assign", new()
        {
            ["employeeId"] = employeeId,
            ["shiftTypeId"] = shiftTypeId,
            ["date"] = date,
        });

    internal static string Cell(string html, string shiftTypeId, string date)
    {
        var start = html.IndexOf($"data-shift=\"{shiftTypeId}\" data-date=\"{date}\"", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No cell for shift type {shiftTypeId} on {date}.");
        return html[start..html.IndexOf("</td>", start, StringComparison.Ordinal)];
    }

    /// <summary>
    /// Reads the antiforgery token from the week page and posts to one of its named handlers.
    /// </summary>
    private static async Task<HttpResponseMessage> PostHandlerAsync(
        HttpClient client, string weekPath, string handler, Dictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(new Uri(weekPath, UriKind.Relative), Token);
        fields["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(page).Groups["token"].Value;
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(new Uri($"{weekPath}?handler={handler}", UriKind.Relative), content, Token);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();

    [GeneratedRegex("href=\"/ShiftTypes/Edit/(?<id>[^\"]+)\"")]
    private static partial Regex ShiftTypeEditLinkPattern();

    [GeneratedRegex("href=\"/Employees/Edit/(?<id>[^\"]+)\"")]
    private static partial Regex EmployeeEditLinkPattern();

    [GeneratedRegex("name=\"assignmentId\" value=\"(?<id>[^\"]+)\"")]
    private static partial Regex AssignmentIdPattern();
}
