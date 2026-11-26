using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

public sealed partial class OnCallRowTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeek_NoShiftTypes_ShowsAllDayOnCallRowForEachDay()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("<div>Rufdienst</div>", html, StringComparison.Ordinal);
        Assert.Contains("ganztägig", html, StringComparison.Ordinal);
        foreach (var day in Enumerable.Range(23, 7))
        {
            Assert.Contains($"data-oncall-date=\"2026-11-{day}\"", html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task PostAssignOnCall_Employee_RedirectsToWeekShowingOnCallOfThatDay()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        using var response = await AssignOnCallAsync(client, employeeId, "2026-11-25");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Week48, response.Headers.Location?.OriginalString);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("<span>Anna Berger</span>", OnCallCell(html, "2026-11-25"), StringComparison.Ordinal);
        Assert.DoesNotContain("<span>Anna Berger</span>", OnCallCell(html, "2026-11-24"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssignOnCall_EmployeeWithWorkShiftSameDay_ShowsBoth()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();

        (await AssignOnCallAsync(client, employeeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("<span>Anna Berger</span>", OnCallCell(html, "2026-11-25"), StringComparison.Ordinal);
        Assert.Contains("<span>Anna Berger</span>", WeekPageTests.Cell(html, shiftTypeId, "2026-11-25"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssignOnCall_TwoEmployeesSameDay_ShowsBoth()
    {
        using var client = _application.CreateClient();
        var anna = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paul = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");

        (await AssignOnCallAsync(client, anna, "2026-11-25")).Dispose();
        (await AssignOnCallAsync(client, paul, "2026-11-25")).Dispose();

        var cell = OnCallCell(await TestApplication.GetHtmlAsync(client, Week48), "2026-11-25");
        Assert.Contains("<span>Anna Berger</span>", cell, StringComparison.Ordinal);
        Assert.Contains("<span>Paul Otto</span>", cell, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRemove_OnCallAssignment_IsNoLongerShown()
    {
        using var client = _application.CreateClient();
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await AssignOnCallAsync(client, employeeId, "2026-11-25")).Dispose();
        var cell = OnCallCell(await TestApplication.GetHtmlAsync(client, Week48), "2026-11-25");
        var assignmentId = AssignmentIdPattern().Match(cell).Groups["id"].Value;

        using var response = await PostHandlerAsync(client, "Remove", new() { ["assignmentId"] = assignmentId });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.DoesNotContain("<span>Anna Berger</span>", OnCallCell(html, "2026-11-25"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssignOnCall_UnknownEmployee_ShowsGermanError()
    {
        using var client = _application.CreateClient();
        await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        (await AssignOnCallAsync(client, Guid.NewGuid().ToString(), "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("Die Person wurde nicht gefunden.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_NoEmployees_ShowsHintAndNoAssignForm()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Es sind noch keine Mitarbeitenden vorhanden.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("+ Zuweisen", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static Task<HttpResponseMessage> AssignOnCallAsync(HttpClient client, string employeeId, string date) =>
        PostHandlerAsync(client, "AssignOnCall", new() { ["employeeId"] = employeeId, ["date"] = date });

    private static string OnCallCell(string html, string date)
    {
        var start = html.IndexOf($"data-oncall-date=\"{date}\"", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No on-call cell on {date}.");
        return html[start..html.IndexOf("</td>", start, StringComparison.Ordinal)];
    }

    private static async Task<HttpResponseMessage> PostHandlerAsync(
        HttpClient client, string handler, Dictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(new Uri(Week48, UriKind.Relative), Token);
        fields["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(page).Groups["token"].Value;
        using var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(new Uri($"{Week48}?handler={handler}", UriKind.Relative), content, Token);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();

    [GeneratedRegex("name=\"assignmentId\" value=\"(?<id>[^\"]+)\"")]
    private static partial Regex AssignmentIdPattern();
}
