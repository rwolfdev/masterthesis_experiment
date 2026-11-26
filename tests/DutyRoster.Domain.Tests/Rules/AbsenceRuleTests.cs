using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class AbsenceRuleTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Tuesday = new(2026, 11, 24);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Thursday = new(2026, 11, 26);
    private static readonly DateOnly Friday = new(2026, 11, 27);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    private static readonly ShiftType Early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
    private static readonly ShiftType Night = ShiftType.CreateWork("Nachtdienst", new TimeOnly(22, 0), new TimeOnly(6, 0), 1).Value;
    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");

    private readonly AbsenceRule _rule = new();

    [Fact]
    public void Evaluate_WorkShiftOnAbsentDay_ReportsAssignmentDuringAbsence()
    {
        var shift = Shift(Anna, Early, Wednesday);

        var violation = Assert.Single(Evaluate([shift], Absent(Anna, Tuesday, Thursday)));

        Assert.Equal(RuleKind.AssignmentDuringAbsence, violation.Rule);
        Assert.Equal(Wednesday, violation.Date);
        Assert.Equal([Anna], violation.EmployeeIds);
        Assert.Equal([shift.AssignmentId], violation.AssignmentIds);
    }

    [Fact]
    public void Evaluate_OnCallOnAbsentDay_ReportsAssignmentDuringAbsence()
    {
        var shift = Shift(Anna, OnCall, Wednesday);

        var violation = Assert.Single(Evaluate([shift], Absent(Anna, Wednesday, Wednesday)));

        Assert.Equal([shift.AssignmentId], violation.AssignmentIds);
    }

    [Theory]
    [InlineData(24)]
    [InlineData(26)]
    public void Evaluate_ShiftOnFirstOrLastDayOfAbsence_ReportsAssignmentDuringAbsence(int day)
    {
        Assert.Single(Evaluate([Shift(Anna, Early, new DateOnly(2026, 11, day))], Absent(Anna, Tuesday, Thursday)));
    }

    [Fact]
    public void Evaluate_ShiftOutsideAbsence_ReportsNothing()
    {
        Assert.Empty(Evaluate([Shift(Anna, Early, Friday)], Absent(Anna, Tuesday, Thursday)));
    }

    [Fact]
    public void Evaluate_NightShiftEndingOnFirstDayOfAbsence_ReportsNothing()
    {
        Assert.Empty(Evaluate([Shift(Anna, Night, Tuesday)], Absent(Anna, Wednesday, Thursday)));
    }

    [Fact]
    public void Evaluate_NightShiftBeginningOnLastDayOfAbsence_ReportsAssignmentDuringAbsence()
    {
        var violation = Assert.Single(Evaluate([Shift(Anna, Night, Thursday)], Absent(Anna, Wednesday, Thursday)));

        Assert.Equal(Thursday, violation.Date);
    }

    [Fact]
    public void Evaluate_AbsenceOfOtherEmployee_ReportsNothing()
    {
        Assert.Empty(Evaluate([Shift(Anna, Early, Wednesday)], Absent(Paul, Tuesday, Thursday)));
    }

    [Fact]
    public void Evaluate_OverlappingAbsences_ReportsAssignmentOnce()
    {
        Assert.Single(Evaluate([Shift(Anna, Early, Wednesday)], Absent(Anna, Tuesday, Thursday), Absent(Anna, Wednesday, Friday)));
    }

    [Fact]
    public void Check_AbsenceAcrossWeekBoundary_ReportsAssignmentsInEachWeek()
    {
        var checker = new ScheduleChecker([_rule], Parameters);
        var absence = Absent(Anna, new DateOnly(2026, 11, 28), new DateOnly(2026, 12, 1));
        ScheduledShift[] shifts = [Shift(Anna, Early, new DateOnly(2026, 11, 29)), Shift(Anna, Early, new DateOnly(2026, 11, 30))];

        var thisWeek = checker.Check(Week48, shifts, [absence]);
        var nextWeek = checker.Check(Week48.Next, shifts, [absence]);

        Assert.Equal(new DateOnly(2026, 11, 29), Assert.Single(thisWeek.Violations).Date);
        Assert.Equal(new DateOnly(2026, 11, 30), Assert.Single(nextWeek.Violations).Date);
    }

    [Fact]
    public void Evaluate_NullContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _rule.Evaluate(null!));
    }

    private static ScheduledShift Shift(Guid employeeId, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employeeId, shiftType.Id, date), shiftType);

    private static Absence Absent(Guid employeeId, DateOnly from, DateOnly to) =>
        Absence.Create(employeeId, from, to, AbsenceKind.Vacation).Value;

    private List<Violation> Evaluate(ScheduledShift[] shifts, params Absence[] absences) =>
        _rule.Evaluate(new ScheduleContext(Week48, shifts, absences, Parameters)).ToList();
}
