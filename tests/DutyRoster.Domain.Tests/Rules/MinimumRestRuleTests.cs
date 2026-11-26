using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class MinimumRestRuleTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly PreviousSunday = new(2026, 11, 22);
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Thursday = new(2026, 11, 26);
    private static readonly DateOnly Sunday = new(2026, 11, 29);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    private static readonly ShiftType Late = Work("Spätdienst", 14, 22);
    private static readonly ShiftType EarlyAtEight = Work("Frühdienst 8", 8, 16);
    private static readonly ShiftType EarlyAtNine = Work("Frühdienst 9", 9, 17);
    private static readonly ShiftType Early = Work("Frühdienst", 6, 14);
    private static readonly ShiftType LateOverlapping = Work("Spätdienst früh", 13, 21);
    private static readonly ShiftType Morning = Work("Vormittag", 6, 10);
    private static readonly ShiftType Midday = Work("Mittag", 10, 14);
    private static readonly ShiftType Night = Work("Nachtdienst", 22, 6);
    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");

    private readonly MinimumRestRule _rule = new();

    [Fact]
    public void Evaluate_TenHoursRestUntilNextDay_ReportsMinimumRest()
    {
        var late = Shift(Anna, Late, Wednesday);
        var early = Shift(Anna, EarlyAtEight, Thursday);

        var violation = Assert.Single(Evaluate(Parameters, late, early));

        Assert.Equal(RuleKind.MinimumRest, violation.Rule);
        Assert.Equal(Thursday, violation.Date);
        Assert.Equal([Anna], violation.EmployeeIds);
        Assert.Equal(new[] { late.AssignmentId, early.AssignmentId }.Order(), violation.AssignmentIds.Order());
    }

    [Fact]
    public void Evaluate_ExactlyMinimumRest_ReportsNothing()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Late, Wednesday), Shift(Anna, EarlyAtNine, Thursday)));
    }

    [Fact]
    public void Evaluate_NightShiftOverMidnight_MeasuresRestFromEndOnNextDay()
    {
        var violation = Assert.Single(Evaluate(Parameters, Shift(Anna, Night, Wednesday), Shift(Anna, Late, Thursday)));

        Assert.Equal(Thursday, violation.Date);
    }

    [Fact]
    public void Evaluate_ShortRestFromSundayToMondayOfNextWeek_ReportsOnMonday()
    {
        var violation = Assert.Single(Evaluate(Parameters, Shift(Anna, Late, Sunday), Shift(Anna, EarlyAtEight, NextMonday)));

        Assert.Equal(NextMonday, violation.Date);
    }

    [Fact]
    public void Check_ShortRestFromPreviousWeek_IsReportedInBothWeeks()
    {
        var checker = new ScheduleChecker([_rule], Parameters);
        ScheduledShift[] shifts = [Shift(Anna, Late, PreviousSunday), Shift(Anna, EarlyAtEight, Monday)];

        var previousWeek = checker.Check(Week48.Previous, shifts, []);
        var thisWeek = checker.Check(Week48, shifts, []);

        Assert.Single(previousWeek.Violations);
        Assert.Single(thisWeek.Violations);
    }

    [Fact]
    public void Evaluate_OverlappingShifts_ReportsNothing()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Early, Wednesday), Shift(Anna, LateOverlapping, Wednesday)));
    }

    [Fact]
    public void Evaluate_OnCallBetweenWorkShifts_IsNotConsidered()
    {
        Assert.Empty(Evaluate(
            Parameters,
            Shift(Anna, Early, Wednesday),
            Shift(Anna, OnCall, Wednesday),
            Shift(Anna, OnCall, Thursday),
            Shift(Anna, Early, Thursday)));
    }

    [Fact]
    public void Evaluate_ConfiguredMinimumRestShorterThanRest_ReportsNothing()
    {
        var parameters = new RuleParameters(TimeSpan.FromHours(9), TimeSpan.FromHours(10));

        Assert.Empty(Evaluate(parameters, Shift(Anna, Late, Wednesday), Shift(Anna, EarlyAtEight, Thursday)));
    }

    [Fact]
    public void Evaluate_ConfiguredMinimumRestLongerThanRest_ReportsMinimumRest()
    {
        var parameters = new RuleParameters(TimeSpan.FromHours(12), TimeSpan.FromHours(10));

        Assert.Single(Evaluate(parameters, Shift(Anna, Late, Wednesday), Shift(Anna, EarlyAtNine, Thursday)));
    }

    [Fact]
    public void Evaluate_DirectlyFollowingShiftsSameDay_ReportsMinimumRest()
    {
        var violation = Assert.Single(Evaluate(Parameters, Shift(Anna, Morning, Wednesday), Shift(Anna, Midday, Wednesday)));

        Assert.Equal(Wednesday, violation.Date);
    }

    [Fact]
    public void Evaluate_ThreeShiftsWithShortRests_ReportsOnlyRestUntilEachNextShift()
    {
        var first = Shift(Anna, Work("A", 6, 8), Wednesday);
        var second = Shift(Anna, Work("B", 10, 12), Wednesday);
        var third = Shift(Anna, Work("C", 14, 16), Wednesday);

        var violations = Evaluate(Parameters, third, first, second);

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, violation => violation.AssignmentIds.Order().SequenceEqual(new[] { first.AssignmentId, second.AssignmentId }.Order()));
        Assert.Contains(violations, violation => violation.AssignmentIds.Order().SequenceEqual(new[] { second.AssignmentId, third.AssignmentId }.Order()));
    }

    [Fact]
    public void Evaluate_ShortRestBetweenShiftsOfDifferentEmployees_ReportsNothing()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Late, Wednesday), Shift(Paul, EarlyAtEight, Thursday)));
    }

    [Fact]
    public void Evaluate_NextShiftDoubleBooked_ReportsRestUntilEachOfThem()
    {
        Assert.Equal(
            2,
            Evaluate(Parameters, Shift(Anna, Late, Wednesday), Shift(Anna, EarlyAtEight, Thursday), Shift(Anna, EarlyAtEight, Thursday)).Count);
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

    private List<Violation> Evaluate(RuleParameters parameters, params ScheduledShift[] shifts) =>
        _rule.Evaluate(new ScheduleContext(Week48, shifts, [], parameters)).ToList();
}
