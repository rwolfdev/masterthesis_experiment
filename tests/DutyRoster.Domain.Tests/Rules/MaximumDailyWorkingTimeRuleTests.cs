using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class MaximumDailyWorkingTimeRuleTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Thursday = new(2026, 11, 26);
    private static readonly DateOnly Sunday = new(2026, 11, 29);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    private static readonly ShiftType Early = Work("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0));
    private static readonly ShiftType AfternoonTwoAndHalf = Work("Nachmittag lang", new TimeOnly(15, 0), new TimeOnly(17, 30));
    private static readonly ShiftType AfternoonTwo = Work("Nachmittag", new TimeOnly(15, 0), new TimeOnly(17, 0));
    private static readonly ShiftType LongNight = Work("Langer Nachtdienst", new TimeOnly(19, 30), new TimeOnly(6, 0));
    private static readonly ShiftType Night = Work("Nachtdienst", new TimeOnly(22, 0), new TimeOnly(6, 0));
    private static readonly ShiftType Day = Work("Tagdienst", new TimeOnly(8, 0), new TimeOnly(18, 0));
    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");

    private readonly MaximumDailyWorkingTimeRule _rule = new();

    [Fact]
    public void Evaluate_TenAndAHalfHoursOnOneDay_ReportsMaximumDailyWorkingTime()
    {
        var early = Shift(Anna, Early, Wednesday);
        var afternoon = Shift(Anna, AfternoonTwoAndHalf, Wednesday);

        var violation = Assert.Single(Evaluate(Parameters, early, afternoon));

        Assert.Equal(RuleKind.MaximumDailyWorkingTime, violation.Rule);
        Assert.Equal(Wednesday, violation.Date);
        Assert.Equal([Anna], violation.EmployeeIds);
        Assert.Equal(new[] { early.AssignmentId, afternoon.AssignmentId }.Order(), violation.AssignmentIds.Order());
    }

    [Fact]
    public void Evaluate_ExactlyMaximum_ReportsNothing()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Early, Wednesday), Shift(Anna, AfternoonTwo, Wednesday)));
    }

    [Fact]
    public void Evaluate_SingleShiftLongerThanMaximum_ReportsMaximumDailyWorkingTime()
    {
        var violation = Assert.Single(Evaluate(Parameters, Shift(Anna, LongNight, Wednesday)));

        Assert.Equal(Wednesday, violation.Date);
    }

    [Fact]
    public void Evaluate_NightShiftOverMidnight_CountsFullyForDayItBeginsOn()
    {
        var violations = Evaluate(Parameters, Shift(Anna, Night, Wednesday), Shift(Anna, AfternoonTwoAndHalf, Wednesday), Shift(Anna, Day, Thursday));

        var violation = Assert.Single(violations);
        Assert.Equal(Wednesday, violation.Date);
    }

    [Fact]
    public void Check_SundayNightShiftIntoNextWeek_IsReportedOnSunday()
    {
        var checker = new ScheduleChecker([_rule], Parameters);

        var result = checker.Check(Week48, [Shift(Anna, LongNight, Sunday)], []);

        Assert.Equal(Sunday, Assert.Single(result.Violations).Date);
    }

    [Fact]
    public void Evaluate_OnCallSameDay_DoesNotCountAsWorkingTime()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Day, Wednesday), Shift(Anna, OnCall, Wednesday)));
    }

    [Fact]
    public void Evaluate_ShiftsOfDifferentEmployees_AreNotSummed()
    {
        Assert.Empty(Evaluate(Parameters, Shift(Anna, Early, Wednesday), Shift(Paul, AfternoonTwoAndHalf, Wednesday)));
    }

    [Fact]
    public void Evaluate_ConfiguredMaximumHigherThanWorkingTime_ReportsNothing()
    {
        var parameters = new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromHours(11));

        Assert.Empty(Evaluate(parameters, Shift(Anna, Early, Wednesday), Shift(Anna, AfternoonTwoAndHalf, Wednesday)));
    }

    [Fact]
    public void Evaluate_ConfiguredMaximumLowerThanWorkingTime_ReportsMaximumDailyWorkingTime()
    {
        var parameters = new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromHours(7));

        Assert.Single(Evaluate(parameters, Shift(Anna, Early, Wednesday)));
    }

    [Fact]
    public void Evaluate_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _rule.Evaluate(null!));
    }

    private static ShiftType Work(string name, TimeOnly start, TimeOnly end) =>
        ShiftType.CreateWork(name, start, end, 1).Value;

    private static ScheduledShift Shift(Guid employeeId, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employeeId, shiftType.Id, date), shiftType);

    private List<Violation> Evaluate(RuleParameters parameters, params ScheduledShift[] shifts) =>
        _rule.Evaluate(new ScheduleContext(Week48, shifts, [], parameters)).ToList();
}
