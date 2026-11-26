using System.Text.RegularExpressions;
using DutyRoster.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests that the registered rules take effect in the week view of the running application.
/// </summary>
public sealed partial class RuleIntegrationTests : IDisposable
{
    private const string Week48 = "/Schedule/2026/48";

    private readonly TestApplication _application = new();

    [Fact]
    public async Task GetWeek_OverlappingShiftsOfSameEmployee_ShowsDoubleBooking()
    {
        using var client = _application.CreateClient();
        var earlyId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var lateId = await WeekPageTests.CreateShiftTypeAsync(client, "Spätdienst", "13:00", "21:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, earlyId, "2026-11-25")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, lateId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("⚠ Doppelbelegung", WeekPageTests.Cell(html, earlyId, "2026-11-25"), StringComparison.Ordinal);
        Assert.Contains("⚠ Doppelbelegung", WeekPageTests.Cell(html, lateId, "2026-11-25"), StringComparison.Ordinal);
        Assert.Contains("<td>Doppelbelegung</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_AdjacentShiftsOfSameEmployee_ShowsNoDoubleBooking()
    {
        using var client = _application.CreateClient();
        var morningId = await WeekPageTests.CreateShiftTypeAsync(client, "Vormittag", "06:00", "10:00");
        var middayId = await WeekPageTests.CreateShiftTypeAsync(client, "Mittag", "10:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, morningId, "2026-11-25")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, middayId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain("Doppelbelegung", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_TenHoursRestUntilNextDay_ShowsMinimumRest()
    {
        using var client = _application.CreateClient();
        var (lateId, earlyId) = await AssignLateAndNextEarlyAsync(client);

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("⚠ Mindestruhezeit", WeekPageTests.Cell(html, lateId, "2026-11-25"), StringComparison.Ordinal);
        Assert.Contains("⚠ Mindestruhezeit", WeekPageTests.Cell(html, earlyId, "2026-11-26"), StringComparison.Ordinal);
        Assert.Contains("<td>Do 26.11.</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_ShorterMinimumRestConfigured_ShowsNoMinimumRest()
    {
        using var application = new TestApplication(services =>
            services.AddSingleton(new RuleParameters(TimeSpan.FromHours(9), TimeSpan.FromHours(10))));
        using var client = application.CreateClient();
        await AssignLateAndNextEarlyAsync(client);

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.DoesNotContain("Mindestruhezeit", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_ShiftLongerThanMaximumDailyWorkingTime_ShowsMaximumDailyWorkingTime()
    {
        using var client = _application.CreateClient();
        var nightId = await WeekPageTests.CreateShiftTypeAsync(client, "Langer Nachtdienst", "19:30", "06:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, nightId, "2026-11-29")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("⚠ Maximale Tagesarbeitszeit", WeekPageTests.Cell(html, nightId, "2026-11-29"), StringComparison.Ordinal);
        Assert.Contains("<td>So 29.11.</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_NoOnCall_ShowsOnCallGapWithoutPersonForEachDay()
    {
        using var client = _application.CreateClient();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Regelverstöße in dieser Woche: 7", html, StringComparison.Ordinal);
        foreach (var day in Enumerable.Range(23, 7))
        {
            Assert.Contains("⚠ Rufdienstlücke", OnCallCell(html, $"2026-11-{day}"), StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task GetWeek_TwoEmployeesOnCallSameDay_ShowsViolationNamingBoth()
    {
        using var client = _application.CreateClient();
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        var paulId = await WeekPageTests.CreateEmployeeAsync(client, "Paul Otto");
        (await AssignOnCallAsync(client, annaId, "2026-11-25")).Dispose();
        (await AssignOnCallAsync(client, paulId, "2026-11-25")).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("<td>Anna Berger, Paul Otto</td>", html, StringComparison.Ordinal);
        Assert.Contains("data-violation=\"OnCallCoverage\"", OnCallCell(html, "2026-11-25"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_ExactlyOneOnCallEachDay_ShowsNoViolations()
    {
        using var client = _application.CreateClient();
        var annaId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        foreach (var day in Enumerable.Range(23, 7))
        {
            (await AssignOnCallAsync(client, annaId, $"2026-11-{day}")).Dispose();
        }

        var html = await TestApplication.GetHtmlAsync(client, Week48);

        Assert.Contains("Keine Regelverstöße in dieser Woche.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Rufdienstlücke", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GetWeek_AbsenceCreatedAfterAssignment_ShowsAssignmentDuringAbsence()
    {
        using var client = _application.CreateClient();
        var earlyId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, earlyId, "2026-11-25")).Dispose();

        (await TestApplication.PostFormAsync(client, $"/Employees/{employeeId}/Absences/Create", new Dictionary<string, string>
        {
            ["From"] = "2026-11-24",
            ["To"] = "2026-11-25",
            ["Kind"] = "Sickness",
        })).Dispose();

        var html = await TestApplication.GetHtmlAsync(client, Week48);
        Assert.Contains("⚠ Einsatz während Abwesenheit", WeekPageTests.Cell(html, earlyId, "2026-11-25"), StringComparison.Ordinal);
        Assert.Contains("<td>Einsatz während Abwesenheit</td>", html, StringComparison.Ordinal);
    }

    public void Dispose() => _application.Dispose();

    private static async Task<HttpResponseMessage> AssignOnCallAsync(HttpClient client, string employeeId, string date)
    {
        var page = await client.GetStringAsync(new Uri(Week48, UriKind.Relative), TestContext.Current.CancellationToken);
        using var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["employeeId"] = employeeId,
            ["date"] = date,
            ["__RequestVerificationToken"] = AntiforgeryTokenPattern().Match(page).Groups["token"].Value,
        });
        return await client.PostAsync(
            new Uri($"{Week48}?handler=AssignOnCall", UriKind.Relative), content, TestContext.Current.CancellationToken);
    }

    private static string OnCallCell(string html, string date)
    {
        var start = html.IndexOf($"data-oncall-date=\"{date}\"", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No on-call cell on {date}.");
        return html[start..html.IndexOf("</td>", start, StringComparison.Ordinal)];
    }

    /// <summary>
    /// Assigns a late shift ending at 22:00 and an early shift beginning at 08:00 on the next day (10 h rest).
    /// </summary>
    private static async Task<(string LateId, string EarlyId)> AssignLateAndNextEarlyAsync(HttpClient client)
    {
        var lateId = await WeekPageTests.CreateShiftTypeAsync(client, "Spätdienst", "14:00", "22:00");
        var earlyId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "08:00", "16:00");
        var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, lateId, "2026-11-25")).Dispose();
        (await WeekPageTests.AssignAsync(client, Week48, employeeId, earlyId, "2026-11-26")).Dispose();
        return (lateId, earlyId);
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
