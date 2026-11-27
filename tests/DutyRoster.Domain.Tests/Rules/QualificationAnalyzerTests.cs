using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class QualificationAnalyzerTests
{
    private static readonly Guid Doctor = Guid.Parse("0193a000-0000-7000-8000-0000000000d1");
    private static readonly Guid Emergency = Guid.Parse("0193a000-0000-7000-8000-0000000000d2");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);

    private static readonly Employee Anna = Employee.Create("Anna", [Emergency]).Value;
    private static readonly Employee Paul = Employee.Create("Paul", [Doctor, Emergency]).Value;
    private static readonly Employee Lena = Employee.Create("Lena", []).Value;
    private static readonly Employee[] Employees = [Anna, Paul, Lena];

    [Fact]
    public void Analyze_OneOfTwoQualifiedAssigned_ReportsMissingQualificationWithActualAndRequired()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 2));

        var shortfalls = QualificationAnalyzer.Analyze(
            Week48, [early], [Shift(Anna, early, Wednesday), Shift(Lena, early, Wednesday)], Employees);

        var wednesday = Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday);
        Assert.Equal(new QualificationShortfall(Wednesday, early.Id, Emergency, 1, 2), wednesday);
    }

    [Fact]
    public void Analyze_NoAssignments_ReportsMissingQualificationForEachDayOfWeek()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [], Employees);

        Assert.Equal(Week48.Days, shortfalls.Select(shortfall => shortfall.Date));
        Assert.All(shortfalls, shortfall => Assert.Equal(0, shortfall.Actual));
    }

    [Fact]
    public void Analyze_SeveralQualificationsMissing_ReportsEachForTheCell()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Doctor, 1), new QualificationRequirement(Emergency, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [Shift(Lena, early, Wednesday)], Employees);

        Assert.Equal(
            [Doctor, Emergency],
            shortfalls.Where(shortfall => shortfall.Date == Wednesday).Select(shortfall => shortfall.QualificationId));
    }

    [Fact]
    public void Analyze_PersonWithBothRequiredQualifications_CountsForEach()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Doctor, 1), new QualificationRequirement(Emergency, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [Shift(Paul, early, Wednesday)], Employees);

        Assert.DoesNotContain(shortfalls, shortfall => shortfall.Date == Wednesday);
    }

    [Fact]
    public void Analyze_SameQualifiedPersonAssignedTwice_CountsOnce()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 2));

        var shortfalls = QualificationAnalyzer.Analyze(
            Week48, [early], [Shift(Anna, early, Wednesday), Shift(Anna, early, Wednesday)], Employees);

        Assert.Equal(1, Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday).Actual);
    }

    [Fact]
    public void Analyze_EnoughQualifiedPersons_ReportsNothingForThatDay()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 2));

        var shortfalls = QualificationAnalyzer.Analyze(
            Week48, [early], [Shift(Anna, early, Wednesday), Shift(Paul, early, Wednesday), Shift(Lena, early, Wednesday)], Employees);

        Assert.DoesNotContain(shortfalls, shortfall => shortfall.Date == Wednesday);
    }

    [Fact]
    public void Analyze_RequiredStaffMetButQualificationMissing_ReportsMissingQualification()
    {
        var early = Work("Frühdienst", 1, new QualificationRequirement(Doctor, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [Shift(Lena, early, Wednesday)], Employees);

        Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday);
    }

    [Fact]
    public void Analyze_ShiftTypeWithoutRequirements_ReportsNothing()
    {
        Assert.Empty(QualificationAnalyzer.Analyze(Week48, [Work("Frühdienst", 3)], [], Employees));
    }

    [Fact]
    public void Analyze_OnCall_IsNotChecked()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");

        Assert.Empty(QualificationAnalyzer.Analyze(Week48, [onCall], [Shift(Lena, onCall, Wednesday)], Employees));
    }

    [Fact]
    public void Analyze_QualifiedPersonInOtherShiftType_DoesNotCount()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 1));
        var late = Work("Spätdienst", 3);

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early, late], [Shift(Anna, late, Wednesday)], Employees);

        Assert.Equal(0, Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday).Actual);
    }

    [Fact]
    public void Analyze_AssignedPersonNotInEmployees_HasNoQualification()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [Shift(Anna, early, Wednesday)], [Lena]);

        Assert.Equal(0, Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday).Actual);
    }

    [Fact]
    public void Analyze_AssignmentsOutsideWeek_AreIgnored()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [early], [Shift(Anna, early, NextMonday)], Employees);

        Assert.Equal(Week48.Days, shortfalls.Select(shortfall => shortfall.Date));
    }

    [Fact]
    public void Analyze_SeveralShiftTypes_ReportsSortedByDayAndShiftTypeOrder()
    {
        var early = Work("Frühdienst", 3, new QualificationRequirement(Emergency, 1));
        var late = Work("Spätdienst", 3, new QualificationRequirement(Doctor, 1));

        var shortfalls = QualificationAnalyzer.Analyze(Week48, [late, early], [], Employees);

        Assert.Equal(14, shortfalls.Count);
        Assert.Equal([late.Id, early.Id], shortfalls.Take(2).Select(shortfall => shortfall.ShiftTypeId));
    }

    [Fact]
    public void Analyze_NullArgument_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => QualificationAnalyzer.Analyze(null!, [], [], []));
        Assert.Throws<ArgumentNullException>(() => QualificationAnalyzer.Analyze(Week48, null!, [], []));
        Assert.Throws<ArgumentNullException>(() => QualificationAnalyzer.Analyze(Week48, [], null!, []));
        Assert.Throws<ArgumentNullException>(() => QualificationAnalyzer.Analyze(Week48, [], [], null!));
    }

    private static ShiftType Work(string name, int requiredStaff, params QualificationRequirement[] requirements) =>
        ShiftType.CreateWork(name, new TimeOnly(6, 0), new TimeOnly(14, 0), requiredStaff, requirements).Value;

    private static ScheduledShift Shift(Employee employee, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employee.Id, shiftType.Id, date), shiftType);
}
