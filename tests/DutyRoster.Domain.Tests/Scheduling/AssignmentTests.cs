using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Scheduling;

public sealed class AssignmentTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    [Fact]
    public void Create_Values_ReturnsAssignmentWithValues()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;

        var assignment = Assignment.Create(EmployeeId, shiftType.Id, Wednesday);

        Assert.NotEqual(Guid.Empty, assignment.Id);
        Assert.Equal(EmployeeId, assignment.EmployeeId);
        Assert.Equal(shiftType.Id, assignment.ShiftTypeId);
        Assert.Equal(Wednesday, assignment.Date);
    }

    [Fact]
    public void Create_SameValuesTwice_CreatesTwoDistinctAssignments()
    {
        var first = Assignment.Create(EmployeeId, ShiftType.OnCallId, Wednesday);
        var second = Assignment.Create(EmployeeId, ShiftType.OnCallId, Wednesday);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Create_EmptyEmployeeId_Throws()
    {
        Assert.Throws<ArgumentException>(() => Assignment.Create(Guid.Empty, ShiftType.OnCallId, Wednesday));
    }

    [Fact]
    public void Create_EmptyShiftTypeId_Throws()
    {
        Assert.Throws<ArgumentException>(() => Assignment.Create(EmployeeId, Guid.Empty, Wednesday));
    }

    [Fact]
    public void Week_DayInWeek_ReturnsWeekOfDay()
    {
        var assignment = Assignment.Create(EmployeeId, ShiftType.OnCallId, Wednesday);

        Assert.Equal(IsoWeek.Create(2026, 48).Value, assignment.Week);
    }

    [Fact]
    public void Week_SundayShiftOverMidnight_BelongsToWeekOfStart()
    {
        var night = ShiftType.CreateWork("Nachtdienst", new TimeOnly(22, 0), new TimeOnly(6, 0), 1).Value;

        var assignment = Assignment.Create(EmployeeId, night.Id, Sunday);

        Assert.Equal(IsoWeek.Create(2026, 48).Value, assignment.Week);
        Assert.Equal(new DateTime(2026, 11, 30, 6, 0, 0, DateTimeKind.Unspecified), assignment.GetPeriod(night).End);
    }

    [Fact]
    public void GetPeriod_SameDayShift_ReturnsPeriodOnDay()
    {
        var early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
        var assignment = Assignment.Create(EmployeeId, early.Id, Wednesday);

        var period = assignment.GetPeriod(early);

        Assert.Equal(new DateTime(2026, 11, 25, 6, 0, 0, DateTimeKind.Unspecified), period.Start);
        Assert.Equal(new DateTime(2026, 11, 25, 14, 0, 0, DateTimeKind.Unspecified), period.End);
    }

    [Fact]
    public void GetPeriod_ShiftTypeChangedAfterAssignment_UsesNewTimes()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
        var assignment = Assignment.Create(EmployeeId, shiftType.Id, Wednesday);

        shiftType.Update("Frühdienst", new TimeOnly(7, 0), new TimeOnly(15, 0), 1);

        Assert.Equal(new DateTime(2026, 11, 25, 7, 0, 0, DateTimeKind.Unspecified), assignment.GetPeriod(shiftType).Start);
    }

    [Fact]
    public void GetPeriod_OtherShiftType_Throws()
    {
        var early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
        var late = ShiftType.CreateWork("Spätdienst", new TimeOnly(14, 0), new TimeOnly(22, 0), 1).Value;
        var assignment = Assignment.Create(EmployeeId, early.Id, Wednesday);

        Assert.Throws<ArgumentException>(() => assignment.GetPeriod(late));
    }

    [Fact]
    public void GetPeriod_OnCall_Throws()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");
        var assignment = Assignment.Create(EmployeeId, onCall.Id, Wednesday);

        Assert.Throws<InvalidOperationException>(() => assignment.GetPeriod(onCall));
    }
}
