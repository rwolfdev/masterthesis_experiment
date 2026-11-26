using System.Text.RegularExpressions;
using DutyRoster.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests the display of violations in the week view (US-8) with test rules, independent of the real rules.
/// </summary>
public sealed partial class ViolationDisplayTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new(services =>
    {
        services.RemoveAll<IScheduleRule>();
        services.AddSingleton<IScheduleRule>(new TestRule(context => context.WorkShifts.Select(shift =>
            new Violation(RuleKind.DoubleBooking, shift.Date, [shift.EmployeeId], [shift.AssignmentId]))));
        services.AddSingleton<IScheduleRule>(new TestRule(context =>
            [new Violation(RuleKind.OnCallCoverage, context.Week.Monday, [], [])]));
    });

    [Fact]
    public async Task GetWeek_ViolationOfAssignment_MarksAssignmentInItsCellWithGermanRule()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var cell = WeekPageTests.Cell(html, shiftTypeId, "2026-11-25");
        Assert.Contains("data-violation=\"DoubleBooking\"", cell, StringComparison.Ordinal);
        Assert.Contains("⚠ Doppelbelegung", cell, StringComparison.Ordinal);
        Assert.DoesNotContain("data-violation", WeekPageTests.Cell(html, shiftTypeId, "2026-11-24"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_OnCallViolationWithoutAssignment_MarksOnCallCellOfThatDay()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("⚠ Rufdienstlücke", OnCallCell(html, "2026-11-23"), StringComparison.Ordinal);
        Assert.DoesNotContain("data-violation", OnCallCell(html, "2026-11-24"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_Violations_ShowsSummaryWithDayRuleAndPerson()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var summary = Summary(html);
        Assert.Contains("Regelverstöße in dieser Woche: 2", summary, StringComparison.Ordinal);
        Assert.Contains("<td>Mi 25.11.</td>", summary, StringComparison.Ordinal);
        Assert.Contains("<td>Doppelbelegung</td>", summary, StringComparison.Ordinal);
        Assert.Contains("<td>Anna Berger</td>", summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_OnCallGapWithoutPerson_ShowsSummaryEntryWithoutPerson()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        var summary = Summary(html);
        Assert.Contains("<td>Mo 23.11.</td>", summary, StringComparison.Ordinal);
        Assert.Contains("<td>Rufdienstlücke</td>", summary, StringComparison.Ordinal);
        Assert.Contains("<td>–</td>", summary, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostRemove_ViolatingAssignment_ShowsCurrentCheckResultWithoutFurtherAction()
    {
        using var client = _application.CreateClient();
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();
        var cell = WeekPageTests.Cell(await TestApplication.GetHtmlAsync(client, Week48), shiftTypeId, "2026-11-25");
        var assignmentId = AssignmentIdPattern().Match(cell).Groups["id"].Value;

        (await RemoveAsync(client, assignmentId)).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.DoesNotContain("Doppelbelegung", html, StringComparison.Ordinal);
        Assert.Contains("Regelverstöße in dieser Woche: 1", Summary(html), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_NoViolations_ShowsNoViolationMarks()
    {
        using var application = new TestApplication(services => services.RemoveAll<IScheduleRule>());
        using var client = application.CreateClient();
        var shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, shiftTypeId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain("data-violation=", html, StringComparison.Ordinal);
        Assert.DoesNotContain("bg-error", html, StringComparison.Ordinal);
        Assert.Contains("Keine Regelverstöße in dieser Woche.", Summary(html), StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static string Summary(string html)
    {
        var start = html.IndexOf("data-violation-summary", StringComparison.Ordinal);
        Assert.True(start >= 0, "No violation summary.");
        return html[start..html.IndexOf("</section>", start, StringComparison.Ordinal)];
    }

    private static string OnCallCell(string html, string date)
    {
        var start = html.IndexOf($"data-oncall-date=\"{date}\"", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No on-call cell on {date}.");
        return html[start..html.IndexOf("</td>", start, StringComparison.Ordinal)];
    }

    private static async Task<HttpResponseMessage> RemoveAsync(HttpClient client, string assignmentId)
    {
        var page = await client.GetStringAsync(new Uri(Week48, UriKind.Relative), TestContext.Current.CancellationToken);
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["assignmentId"] = assignmentId,
            ["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(page).Groups["token"].Value,
        });
        return await client.PostAsync(
            new Uri($"{Week48}?handler=Remove", UriKind.Relative), content, TestContext.Current.CancellationToken);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();

    [GeneratedRegex("name=\"assignmentId\" value=\"(?<id>[^\"]+)\"")]
    private static partial Regex AssignmentIdPattern();

    private sealed class TestRule(Func<ScheduleContext, IEnumerable<Violation>> evaluate) : IScheduleRule
    {
        public IEnumerable<Violation> Evaluate(ScheduleContext context) => evaluate(context);
    }
}
