using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekCheckServiceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly PreviousMonday = new(2026, 11, 16);
    private static readonly DateOnly NextSunday = new(2026, 12, 6);
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly InMemoryAbsenceRepository _absences;

    public WeekCheckServiceTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _absences = new InMemoryAbsenceRepository(_unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CheckWeekAsync_NoRules_ReturnsNoViolations()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _assignments.Seed(EmployeeId, early.Id, Monday);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences);

        var result = await service.CheckWeekAsync(Week48, Token);

        Assert.False(result.HasViolations);
    }

    [Fact]
    public async Task CheckWeekAsync_RuleReportsViolationInWeek_ReturnsViolation()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        var assignment = _assignments.Seed(EmployeeId, early.Id, Monday);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences, DelegateRule.EveryWorkShift());

        var result = await service.CheckWeekAsync(Week48, Token);

        var violation = Assert.Single(result.Violations);
        Assert.Equal(Monday, violation.Date);
        Assert.Equal([assignment.Id], violation.AssignmentIds);
    }

    [Fact]
    public async Task CheckWeekAsync_Assignments_PassesAssignmentsFromPreviousToNextWeekToRules()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        var first = _assignments.Seed(EmployeeId, early.Id, PreviousMonday);
        var onCall = _assignments.Seed(EmployeeId, ShiftType.OnCallId, Monday);
        var last = _assignments.Seed(EmployeeId, early.Id, NextSunday);
        _assignments.Seed(EmployeeId, early.Id, PreviousMonday.AddDays(-1));
        _assignments.Seed(EmployeeId, early.Id, NextSunday.AddDays(1));
        var rule = new DelegateRule(_ => []);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences, rule);

        await service.CheckWeekAsync(Week48, Token);

        var context = Assert.Single(rule.Contexts);
        Assert.Equal(
            new[] { first.Id, onCall.Id, last.Id }.Order(),
            context.Shifts.Select(shift => shift.AssignmentId).Order());
        Assert.Equal(Week48, context.Week);
        Assert.Same(WeekScheduleServiceFactory.DefaultParameters, context.Parameters);
    }

    [Fact]
    public async Task CheckWeekAsync_Absences_PassesAbsencesOverlappingPreviousToNextWeekToRules()
    {
        var overlapping = _absences.Seed(EmployeeId, PreviousMonday.AddDays(-3), PreviousMonday, AbsenceKind.Vacation);
        _absences.Seed(EmployeeId, NextSunday.AddDays(1), NextSunday.AddDays(5), AbsenceKind.Sickness);
        var rule = new DelegateRule(_ => []);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences, rule);

        await service.CheckWeekAsync(Week48, Token);

        Assert.Same(overlapping, Assert.Single(Assert.Single(rule.Contexts).Absences));
    }

    [Fact]
    public async Task CheckWeekAsync_ShiftTypeChanged_UsesCurrentTimes()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _assignments.Seed(EmployeeId, early.Id, Monday);
        early.Update("Frühdienst", new TimeOnly(5, 0), new TimeOnly(13, 0), 1);
        var rule = new DelegateRule(_ => []);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences, rule);

        await service.CheckWeekAsync(Week48, Token);

        var shift = Assert.Single(Assert.Single(rule.Contexts).Shifts);
        Assert.Equal(Monday.ToDateTime(new TimeOnly(5, 0)), shift.Period!.Start);
    }

    [Fact]
    public async Task CheckWeekAsync_ShiftTypeUnderstaffed_ReturnsShortfallWithActualAndRequired()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 3);
        _assignments.Seed(EmployeeId, early.Id, Monday);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences);

        var result = await service.CheckWeekAsync(Week48, Token);

        Assert.Equal(7, result.Shortfalls.Count);
        Assert.Equal(new StaffingShortfall(Monday, early.Id, 1, 3), result.Shortfalls[0]);
        Assert.False(result.HasViolations);
    }

    [Fact]
    public async Task CheckWeekAsync_RequiredStaffChanged_UsesNewRequiredStaff()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _assignments.Seed(EmployeeId, early.Id, Monday);
        early.Update("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 2);
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences);

        var result = await service.CheckWeekAsync(Week48, Token);

        Assert.Equal(new StaffingShortfall(Monday, early.Id, 1, 2), result.Shortfalls[0]);
    }

    [Fact]
    public async Task CheckWeekAsync_NoOnCall_ReturnsNoShortfallForOnCall()
    {
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences, new OnCallCoverageRule());

        var result = await service.CheckWeekAsync(Week48, Token);

        Assert.Equal(7, result.Violations.Count);
        Assert.Empty(result.Shortfalls);
    }

    [Fact]
    public async Task CheckWeekAsync_NullWeek_Throws()
    {
        var service = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _shiftTypes, _absences);

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CheckWeekAsync(null!, Token));
    }
}
