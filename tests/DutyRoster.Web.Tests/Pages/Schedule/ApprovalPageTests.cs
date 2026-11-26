using System.Net;
using System.Text.RegularExpressions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests the approval status and the approval action in the week view (US-15).
/// </summary>
public sealed partial class ApprovalPageTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeek_NewWeek_ShowsNotApproved()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("data-approval-status=\"not-approved\"", html, StringComparison.Ordinal);
        Assert.Contains("Nicht freigegeben", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_WithViolations_ShowsDisabledApprovalWithReason()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("type=\"button\" disabled>Freigeben</button>", html, StringComparison.Ordinal);
        Assert.Contains("Freigabe nicht möglich: Der Plan enthält Regelverstöße oder Rufdienstlücken", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostApprove_WithOnCallGaps_ShowsReasonAndStaysNotApproved()
    {
        using var client = _application.CreateClient();

        // An employee makes the page contain assign forms with the antiforgery token; the week keeps its on-call gaps.
        await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");

        using var response = await PostHandlerAsync(client, "Approve", []);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Week48, response.Headers.Location?.OriginalString);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains(
            "Der Plan kann nicht freigegeben werden, weil er Regelverstöße oder Rufdienstlücken enthält.", html, StringComparison.Ordinal);
        Assert.Contains("data-approval-status=\"not-approved\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostApprove_NoViolations_ShowsApproved()
    {
        using var client = _application.CreateClient();
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        await CoverOnCallAsync(client, annaId);

        (await PostHandlerAsync(client, "Approve", [])).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("data-approval-status=\"approved\"", html, StringComparison.Ordinal);
        Assert.Contains("✓ Freigegeben", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostApprove_OnlyUnderstaffing_ShowsApproved()
    {
        using var client = _application.CreateClient();
        await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        await CoverOnCallAsync(client, annaId);

        (await PostHandlerAsync(client, "Approve", [])).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("Unterbesetzt", html, StringComparison.Ordinal);
        Assert.Contains("data-approval-status=\"approved\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostAssign_ApprovedPlanGetsViolation_StaysEditableAndShowsNotApproved()
    {
        using var client = _application.CreateClient();
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paulId = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");
        await CoverOnCallAsync(client, annaId);
        (await PostHandlerAsync(client, "Approve", [])).Dispose();

        using var response = await PostHandlerAsync(client, "AssignOnCall", new() { ["employeeId"] = paulId, ["date"] = "2026-11-25" });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("data-approval-status=\"not-approved\"", html, StringComparison.Ordinal);
        Assert.Contains("<td>Anna Berger, Paul Otto</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_ApprovedPlan_ShowsNoApprovalButton()
    {
        using var client = _application.CreateClient();
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        await CoverOnCallAsync(client, annaId);
        (await PostHandlerAsync(client, "Approve", [])).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain(">Freigeben</button>", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static async Task CoverOnCallAsync(HttpClient client, string employeeId)
    {
        foreach (var day in Enumerable.Range(23, 7))
        {
            (await PostHandlerAsync(client, "AssignOnCall", new() { ["employeeId"] = employeeId, ["date"] = $"2026-11-{day}" })).Dispose();
        }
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
}
