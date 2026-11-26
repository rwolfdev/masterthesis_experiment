using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class DoubleBookingRuleTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Thursday = new(2026, 11, 26);
    private static readonly DateOnly Sunday = new(2026, 11, 29);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    private static readonly ShiftType Early = Work("Frühdienst", 6, 14);
    private static readonly ShiftType Late = Work("Spätdienst", 13, 21);
    private static readonly ShiftType Morning = Work("Vormittag", 6, 10);
    private static readonly ShiftType Midday = Work("Mittag", 10, 14);
    private static readonly ShiftType Night = Work("Nachtdienst", 22, 6);
    private static readonly ShiftType Dawn = Work("Frühdienst früh", 5, 13);
    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");

    private readonly DoubleBookingRule _rule = new();

    [Fact]
    public void Evaluate_OverlappingWorkShiftsOfSameEmployee_ReportsDoubleBooking()
    {
        var early = Shift(Anna, Early, Wednesday);
        var late = Shift(Anna, Late, Wednesday);

        var violation = Assert.Single(Evaluate(early, late));

        Assert.Equal(RuleKind.DoubleBooking, violation.Rule);
        Assert.Equal(Wednesday, violation.Date);
        Assert.Equal([Anna], violation.EmployeeIds);
        Assert.Equal(new[] { early.AssignmentId, late.AssignmentId }.Order(), violation.AssignmentIds.Order());
    }

    [Fact]
    public void Evaluate_SameShiftTwice_ReportsDoubleBooking()
    {
        Assert.Single(Evaluate(Shift(Anna, Early, Wednesday), Shift(Anna, Early, Wednesday)));
    }

    [Fact]
    public void Evaluate_AdjacentShiftsWithoutOverlap_ReportsNothing()
    {
        Assert.Empty(Evaluate(Shift(Anna, Morning, Wednesday), Shift(Anna, Midday, Wednesday)));
    }

    [Fact]
    public void Evaluate_OverlappingShiftsOfDifferentEmployees_ReportsNothing()
    {
        Assert.Empty(Evaluate(Shift(Anna, Early, Wednesday), Shift(Paul, Late, Wednesday)));
    }

    [Fact]
    public void Evaluate_NightShiftOverlappingEarlyShiftOfNextDay_ReportsOnDayOfLaterShift()
    {
        var night = Shift(Anna, Night, Wednesday);
        var early = Shift(Anna, Dawn, Thursday);

        var violation = Assert.Single(Evaluate(night, early));

        Assert.Equal(Thursday, violation.Date);
        Assert.Equal(new[] { night.AssignmentId, early.AssignmentId }.Order(), violation.AssignmentIds.Order());
    }

    [Fact]
    public void Evaluate_SundayNightShiftOverlappingMondayOfNextWeek_ReportsOnMonday()
    {
        var night = Shift(Anna, Night, Sunday);
        var early = Shift(Anna, Dawn, NextMonday);

        var violation = Assert.Single(Evaluate(night, early));

        Assert.Equal(NextMonday, violation.Date);
    }

    [Fact]
    public void Check_SundayNightShiftOverlappingMondayOfNextWeek_IsReportedInBothWeeks()
    {
        var checker = new ScheduleChecker([_rule], Parameters);
        ScheduledShift[] shifts = [Shift(Anna, Night, Sunday), Shift(Anna, Dawn, NextMonday)];

        var thisWeek = checker.Check(Week48, shifts, []);
        var nextWeek = checker.Check(Week48.Next, shifts, []);

        Assert.Single(thisWeek.Violations);
        Assert.Single(nextWeek.Violations);
    }

    [Fact]
    public void Evaluate_NightShiftEndingWhenNextShiftBegins_ReportsNothing()
    {
        Assert.Empty(Evaluate(Shift(Anna, Night, Wednesday), Shift(Anna, Early, Thursday)));
    }

    [Fact]
    public void Evaluate_OnCallAndWorkShiftSameDay_ReportsNothing()
    {
        Assert.Empty(Evaluate(Shift(Anna, OnCall, Wednesday), Shift(Anna, Early, Wednesday)));
    }

    [Fact]
    public void Evaluate_TwoOnCallAssignmentsSameDay_ReportsNothing()
    {
        Assert.Empty(Evaluate(Shift(Anna, OnCall, Wednesday), Shift(Anna, OnCall, Wednesday)));
    }

    [Fact]
    public void Evaluate_ThreeMutuallyOverlappingShifts_ReportsEachPair()
    {
        Assert.Equal(3, Evaluate(Shift(Anna, Early, Wednesday), Shift(Anna, Late, Wednesday), Shift(Anna, Early, Wednesday)).Count);
    }

    [Fact]
    public void Evaluate_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _rule.Evaluate(null!));
    }

    private static ShiftType Work(string name, int startHour, int endHour) =>
        ShiftType.CreateWork(name, new TimeOnly(startHour, 0), new TimeOnly(endHour, 0), 1).Value;

    private static ScheduledShift Shift(Guid employeeId, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employeeId, shiftType.Id, date), shiftType);

    private List<Violation> Evaluate(params ScheduledShift[] shifts) =>
        _rule.Evaluate(new ScheduleContext(Week48, shifts, [], Parameters)).ToList();
}
