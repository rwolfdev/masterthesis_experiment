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

    public void Dispose() => _application.Dispose();
}
