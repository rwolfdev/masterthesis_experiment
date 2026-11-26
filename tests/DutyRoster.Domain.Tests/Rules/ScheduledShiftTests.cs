using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class ScheduledShiftTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    [Fact]
    public void From_WorkShiftOverMidnight_ReturnsWorkShiftWithPeriodIntoNextDay()
    {
        var night = ShiftType.CreateWork("Nachtdienst", new TimeOnly(22, 0), new TimeOnly(6, 0), 1).Value;
        var assignment = Assignment.Create(EmployeeId, night.Id, Sunday);

        var shift = ScheduledShift.From(assignment, night);

        Assert.Equal(assignment.Id, shift.AssignmentId);
        Assert.Equal(EmployeeId, shift.EmployeeId);
        Assert.Equal(night.Id, shift.ShiftTypeId);
        Assert.Equal(Sunday, shift.Date);
        Assert.True(shift.IsWork);
        Assert.Equal(
            new TimePeriod(new DateTime(2026, 11, 29, 22, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 11, 30, 6, 0, 0, DateTimeKind.Unspecified)),
            shift.Period);
    }

    [Fact]
    public void From_OnCall_ReturnsOnCallShiftWithoutPeriod()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");
        var assignment = Assignment.Create(EmployeeId, onCall.Id, Sunday);

        var shift = ScheduledShift.From(assignment, onCall);

        Assert.Equal(ShiftKind.OnCall, shift.Kind);
        Assert.False(shift.IsWork);
        Assert.Null(shift.Period);
    }

    [Fact]
    public void From_OtherShiftType_Throws()
    {
        var early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
        var assignment = Assignment.Create(EmployeeId, ShiftType.OnCallId, Sunday);

        Assert.Throws<ArgumentException>(() => ScheduledShift.From(assignment, early));
    }
}
