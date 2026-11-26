using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class OnCallCoverageRuleTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");
    private static readonly ShiftType Early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;

    private readonly OnCallCoverageRule _rule = new();

    [Fact]
    public void Evaluate_NoOnCallInWeek_ReportsGapWithoutEmployeeForEachDay()
    {
        var violations = Evaluate();

        Assert.Equal(Week48.Days, violations.Select(violation => violation.Date));
        Assert.All(violations, violation =>
        {
            Assert.Equal(RuleKind.OnCallCoverage, violation.Rule);
            Assert.Empty(violation.EmployeeIds);
            Assert.Empty(violation.AssignmentIds);
        });
    }

    [Fact]
    public void Evaluate_ExactlyOneOnCallEachDay_ReportsNothing()
    {
        Assert.Empty(Evaluate(Week48.Days.Select(day => Shift(Anna, OnCall, day)).ToArray()));
    }

    [Fact]
    public void Evaluate_OneDayWithoutOnCall_ReportsGapOnlyForThatDay()
    {
        var shifts = Week48.Days.Where(day => day != Wednesday).Select(day => Shift(Anna, OnCall, day)).ToArray();

        var violation = Assert.Single(Evaluate(shifts));

        Assert.Equal(Wednesday, violation.Date);
        Assert.Empty(violation.EmployeeIds);
    }

    [Fact]
    public void Evaluate_TwoEmployeesOnCallSameDay_ReportsViolationNamingBoth()
    {
        var anna = Shift(Anna, OnCall, Wednesday);
        var paul = Shift(Paul, OnCall, Wednesday);

        var violation = Assert.Single(Evaluate(FullWeekExcept(Wednesday, anna, paul)));

        Assert.Equal(Wednesday, violation.Date);
        Assert.Equal(new[] { Anna, Paul }.Order(), violation.EmployeeIds.Order());
        Assert.Equal(new[] { anna.AssignmentId, paul.AssignmentId }.Order(), violation.AssignmentIds.Order());
    }

    [Fact]
    public void Evaluate_SameEmployeeOnCallTwiceSameDay_ReportsViolation()
    {
        var first = Shift(Anna, OnCall, Wednesday);
        var second = Shift(Anna, OnCall, Wednesday);

        var violation = Assert.Single(Evaluate(FullWeekExcept(Wednesday, first, second)));

        Assert.Equal([Anna], violation.EmployeeIds);
        Assert.Equal(2, violation.AssignmentIds.Count);
    }

    [Fact]
    public void Evaluate_OnlyWorkShiftOnDay_ReportsGap()
    {
        var violation = Assert.Single(Evaluate(FullWeekExcept(Wednesday, Shift(Anna, Early, Wednesday))));

        Assert.Empty(violation.EmployeeIds);
    }

    [Fact]
    public void Evaluate_DaysOutsideCheckedWeek_AreNotChecked()
    {
        var shifts = FullWeekExcept(null, Shift(Anna, OnCall, NextMonday), Shift(Paul, OnCall, NextMonday));

        Assert.Empty(Evaluate(shifts));
    }

    [Fact]
    public void Evaluate_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _rule.Evaluate(null!));
    }

    private static ScheduledShift Shift(Guid employeeId, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employeeId, shiftType.Id, date), shiftType);

    /// <summary>
    /// One on-call assignment on every day of the week except <paramref name="except"/>, plus the given shifts.
    /// </summary>
    private static ScheduledShift[] FullWeekExcept(DateOnly? except, params ScheduledShift[] shifts) =>
        Week48.Days.Where(day => day != except).Select(day => Shift(Anna, OnCall, day)).Concat(shifts).ToArray();

    private List<Violation> Evaluate(params ScheduledShift[] shifts) =>
        _rule.Evaluate(new ScheduleContext(Week48, shifts, [], Parameters)).ToList();
}
