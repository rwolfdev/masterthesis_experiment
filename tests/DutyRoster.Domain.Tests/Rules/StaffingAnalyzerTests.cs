using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class StaffingAnalyzerTests
{
    private static readonly Guid Anna = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid Paul = Guid.Parse("0193a000-0000-7000-8000-000000000002");
    private static readonly Guid Lena = Guid.Parse("0193a000-0000-7000-8000-000000000003");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly NextMonday = new(2026, 11, 30);

    private static readonly ShiftType EarlyForThree = Work("Frühdienst", 3);
    private static readonly ShiftType LateForOne = Work("Spätdienst", 1);
    private static readonly ShiftType OnCall = ShiftType.CreateOnCall("Rufdienst");

    [Fact]
    public void Analyze_TwoOfThreeAssigned_ReportsShortfallWithActualAndRequired()
    {
        var shortfalls = StaffingAnalyzer.Analyze(
            Week48, [EarlyForThree], [Shift(Anna, EarlyForThree, Wednesday), Shift(Paul, EarlyForThree, Wednesday)]);

        var wednesday = Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday);
        Assert.Equal(new StaffingShortfall(Wednesday, EarlyForThree.Id, 2, 3), wednesday);
    }

    [Fact]
    public void Analyze_NoAssignments_ReportsShortfallForEachDayOfWeek()
    {
        var shortfalls = StaffingAnalyzer.Analyze(Week48, [EarlyForThree], []);

        Assert.Equal(Week48.Days, shortfalls.Select(shortfall => shortfall.Date));
        Assert.All(shortfalls, shortfall => Assert.Equal(0, shortfall.Actual));
    }

    [Fact]
    public void Analyze_SeveralShiftTypes_ReportsSortedByDayAndShiftTypeOrder()
    {
        var shortfalls = StaffingAnalyzer.Analyze(Week48, [LateForOne, EarlyForThree], []);

        Assert.Equal(14, shortfalls.Count);
        Assert.Equal([LateForOne.Id, EarlyForThree.Id], shortfalls.Take(2).Select(shortfall => shortfall.ShiftTypeId));
    }

    [Fact]
    public void Analyze_AssignedEqualToRequired_ReportsNothingForThatDay()
    {
        var shortfalls = StaffingAnalyzer.Analyze(Week48, [LateForOne], [Shift(Anna, LateForOne, Wednesday)]);

        Assert.DoesNotContain(shortfalls, shortfall => shortfall.Date == Wednesday);
    }

    [Fact]
    public void Analyze_MoreAssignedThanRequired_ReportsNothingForThatDay()
    {
        var shortfalls = StaffingAnalyzer.Analyze(
            Week48, [LateForOne], [Shift(Anna, LateForOne, Wednesday), Shift(Paul, LateForOne, Wednesday)]);

        Assert.DoesNotContain(shortfalls, shortfall => shortfall.Date == Wednesday);
    }

    [Fact]
    public void Analyze_SameEmployeeAssignedTwice_CountsOnce()
    {
        var shortfalls = StaffingAnalyzer.Analyze(
            Week48,
            [EarlyForThree],
            [Shift(Anna, EarlyForThree, Wednesday), Shift(Anna, EarlyForThree, Wednesday), Shift(Paul, EarlyForThree, Wednesday)]);

        Assert.Equal(2, Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday).Actual);
    }

    [Fact]
    public void Analyze_AssignmentsOfOtherShiftType_DoNotCount()
    {
        var shortfalls = StaffingAnalyzer.Analyze(
            Week48, [EarlyForThree, LateForOne], [Shift(Anna, LateForOne, Wednesday), Shift(Paul, LateForOne, Wednesday), Shift(Lena, LateForOne, Wednesday)]);

        Assert.Equal(0, Assert.Single(shortfalls, shortfall => shortfall.Date == Wednesday).Actual);
    }

    [Fact]
    public void Analyze_OnCall_IsNotChecked()
    {
        Assert.Empty(StaffingAnalyzer.Analyze(Week48, [OnCall], []));
    }

    [Fact]
    public void Analyze_AssignmentsOutsideWeek_AreIgnored()
    {
        var shortfalls = StaffingAnalyzer.Analyze(Week48, [LateForOne], [Shift(Anna, LateForOne, NextMonday)]);

        Assert.Equal(Week48.Days, shortfalls.Select(shortfall => shortfall.Date));
    }

    [Fact]
    public void Analyze_NullWeek_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => StaffingAnalyzer.Analyze(null!, [], []));
    }

    private static ShiftType Work(string name, int requiredStaff) =>
        ShiftType.CreateWork(name, new TimeOnly(6, 0), new TimeOnly(14, 0), requiredStaff).Value;

    private static ScheduledShift Shift(Guid employeeId, ShiftType shiftType, DateOnly date) =>
        ScheduledShift.From(Assignment.Create(employeeId, shiftType.Id, date), shiftType);
}
