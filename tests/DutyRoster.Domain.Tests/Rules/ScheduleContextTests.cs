using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class ScheduleContextTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly RuleParameters Parameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    [Fact]
    public void WorkShifts_WorkAndOnCallShifts_ReturnsOnlyWorkShifts()
    {
        var early = ShiftType.CreateWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1).Value;
        var onCall = ShiftType.CreateOnCall("Rufdienst");
        var work = ScheduledShift.From(Assignment.Create(EmployeeId, early.Id, Monday), early);
        var onCallShift = ScheduledShift.From(Assignment.Create(EmployeeId, onCall.Id, Monday), onCall);

        var context = new ScheduleContext(Week48, [work, onCallShift], [], Parameters);

        Assert.Same(work, Assert.Single(context.WorkShifts));
    }

    [Fact]
    public void Constructor_NullWeek_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ScheduleContext(null!, [], [], Parameters));
    }

    [Fact]
    public void Constructor_NullParameters_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ScheduleContext(Week48, [], [], null!));
    }
}
