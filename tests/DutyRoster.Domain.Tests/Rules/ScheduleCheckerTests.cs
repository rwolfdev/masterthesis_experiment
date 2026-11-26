using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class ScheduleCheckerTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Sunday = new(2026, 11, 29);
    private static readonly DateOnly PreviousSunday = new(2026, 11, 22);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));
    private static readonly ShiftType Early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;

    [Fact]
    public void Check_NoRules_ReturnsNoViolations()
    {
        var checker = new ScheduleChecker([], Parameters);

        var result = checker.Check(Week48, [Shift(Monday)], []);

        Assert.Empty(result.Violations);
        Assert.False(result.HasViolations);
    }

    [Fact]
    public void Check_ViolationOnDayInWeek_IsReported()
    {
        var violation = new Violation(RuleKind.OnCallCoverage, Sunday, [], []);
        var checker = new ScheduleChecker([new FixedRule(violation)], Parameters);

        var result = checker.Check(Week48, [], []);

        Assert.Same(violation, Assert.Single(result.Violations));
        Assert.True(result.HasViolations);
    }

    [Fact]
    public void Check_ViolationInPreviousWeekInvolvingAssignmentInWeek_IsReported()
    {
        var previousShift = Shift(PreviousSunday);
        var weekShift = Shift(Monday);
        var violation = new Violation(
            RuleKind.MinimumRest, PreviousSunday, [EmployeeId], [previousShift.AssignmentId, weekShift.AssignmentId]);
        var checker = new ScheduleChecker([new FixedRule(violation)], Parameters);

        var result = checker.Check(Week48, [previousShift, weekShift], []);

        Assert.Same(violation, Assert.Single(result.Violations));
    }

    [Fact]
    public void Check_ViolationInNextWeekInvolvingAssignmentInWeek_IsReported()
    {
        var weekShift = Shift(Sunday);
        var nextShift = Shift(NextMonday);
        var violation = new Violation(
            RuleKind.MinimumRest, NextMonday, [EmployeeId], [weekShift.AssignmentId, nextShift.AssignmentId]);
        var checker = new ScheduleChecker([new FixedRule(violation)], Parameters);

        var result = checker.Check(Week48, [weekShift, nextShift], []);

        Assert.Same(violation, Assert.Single(result.Violations));
    }

    [Fact]
    public void Check_ViolationOutsideWeekWithoutAssignmentInWeek_IsNotReported()
    {
        var previousShift = Shift(PreviousSunday);
        var violation = new Violation(RuleKind.MaximumDailyWorkingTime, PreviousSunday, [EmployeeId], [previousShift.AssignmentId]);
        var checker = new ScheduleChecker([new FixedRule(violation)], Parameters);

        var result = checker.Check(Week48, [previousShift, Shift(Monday)], []);

        Assert.Empty(result.Violations);
    }

    [Fact]
    public void Check_SeveralRules_ReportsViolationsOfAllRulesSortedByDayAndRule()
    {
        var sundayGap = new Violation(RuleKind.OnCallCoverage, Sunday, [], []);
        var mondayGap = new Violation(RuleKind.OnCallCoverage, Monday, [], []);
        var mondayRest = new Violation(RuleKind.MinimumRest, Monday, [EmployeeId], []);
        var checker = new ScheduleChecker([new FixedRule(sundayGap, mondayGap), new FixedRule(mondayRest)], Parameters);

        var result = checker.Check(Week48, [], []);

        Assert.Equal([mondayRest, mondayGap, sundayGap], result.Violations);
    }

    [Fact]
    public void Check_Rule_ReceivesWeekShiftsAbsencesAndParameters()
    {
        var rule = new FixedRule();
        var checker = new ScheduleChecker([rule], Parameters);
        var shift = Shift(PreviousSunday);
        var absence = Absence.Create(EmployeeId, Monday, Sunday, AbsenceKind.Vacation).Value;

        checker.Check(Week48, [shift], [absence]);

        var context = Assert.Single(rule.Contexts);
        Assert.Equal(Week48, context.Week);
        Assert.Same(shift, Assert.Single(context.Shifts));
        Assert.Same(absence, Assert.Single(context.Absences));
        Assert.Same(Parameters, context.Parameters);
    }

    [Fact]
    public void Constructor_NullRules_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ScheduleChecker(null!, Parameters));
    }

    [Fact]
    public void Constructor_NullParameters_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ScheduleChecker([], null!));
    }

    private static ScheduledShift Shift(DateOnly date) =>
        ScheduledShift.From(Assignment.Create(EmployeeId, Early.Id, date), Early);

    private sealed class FixedRule(params Violation[] violations) : IScheduleRule
    {
        public List<ScheduleContext> Contexts { get; } = [];

        public IEnumerable<Violation> Evaluate(ScheduleContext context)
        {
            Contexts.Add(context);
            return violations;
        }
    }
}
