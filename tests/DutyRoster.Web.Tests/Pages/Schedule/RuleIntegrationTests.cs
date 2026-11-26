using DutyRoster.Domain.Rules;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests that the registered rules take effect in the week view of the running application.
/// </summary>
public sealed class RuleIntegrationTests : IDisposable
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

    public void Dispose() => _application.Dispose();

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
}
