using DutyRoster.Application.Approval;
using DutyRoster.Application.Employees;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Application.Tests.Scheduling;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Approval;

/// <summary>
/// Approval scenarios with missing qualifications (US-18), wired with in-memory repositories and the real rules.
/// </summary>
public sealed class QualificationApprovalTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly IsoWeek Week49 = IsoWeek.Create(2026, 49).Value;
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryQualificationRepository _qualifications;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly InMemoryWeekPlanRepository _weekPlans;
    private readonly ApprovalService _approval;
    private readonly WeekScheduleService _schedule;
    private readonly EmployeeService _employeeService;
    private readonly ShiftTypeService _shiftTypeService;

    public QualificationApprovalTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _qualifications = new InMemoryQualificationRepository(_unitOfWork);
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _weekPlans = new InMemoryWeekPlanRepository(_unitOfWork);
        var absences = new InMemoryAbsenceRepository(_unitOfWork);
        _qualifications.Seed("Notfall");

        IScheduleRule[] rules =
        [
            new DoubleBookingRule(),
            new MinimumRestRule(),
            new MaximumDailyWorkingTimeRule(),
            new AbsenceRule(),
            new OnCallCoverageRule(),
        ];
        var weekCheck = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _employees, _shiftTypes, absences, rules);
        var revalidator = new ApprovalRevalidator(_weekPlans, weekCheck, _unitOfWork);

        _approval = new ApprovalService(_weekPlans, weekCheck, _unitOfWork);
        _schedule = WeekScheduleServiceFactory.Create(
            _assignments,
            _employees,
            _qualifications,
            _shiftTypes,
            absences,
            _weekPlans,
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)),
            rules);
        _employeeService = new EmployeeService(_employees, _qualifications, _unitOfWork, revalidator);
        _shiftTypeService = new ShiftTypeService(_shiftTypes, _qualifications, revalidator);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Guid Emergency => _qualifications.Stored.Single().Id;

    [Fact]
    public async Task ApproveAsync_MissingQualificationNotAllowed_ReturnsHasQualificationShortfallsAndStoresNothing()
    {
        CoverOnCall(Week48);
        SeedEarlyRequiringEmergency();

        var result = await _approval.ApproveAsync(Week48, Token);

        Assert.Equal(WeekPlanErrors.HasQualificationShortfalls, result.Error);
        Assert.Empty(_weekPlans.Stored);
    }

    [Fact]
    public async Task ApproveAsync_MissingQualificationAllowed_Approves()
    {
        CoverOnCall(Week48);
        SeedEarlyRequiringEmergency();
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);

        var result = await _approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
        Assert.True(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task ApproveAsync_OnCallGapWithAllowedMissingQualification_ReturnsHasViolations()
    {
        SeedEarlyRequiringEmergency();
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);

        var result = await _approval.ApproveAsync(Week48, Token);

        Assert.Equal(WeekPlanErrors.HasViolations, result.Error);
        Assert.False(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task ApproveAsync_OnlyStaffShortfall_Approves()
    {
        CoverOnCall(Week48);
        _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task SetQualificationShortfallAllowedAsync_NoPlan_CreatesNotApprovedPlanWithSettingForThisWeekOnly()
    {
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);

        var plan = Assert.Single(_weekPlans.Stored);
        Assert.Equal(Week48, plan.Week);
        Assert.True(plan.AllowsQualificationShortfall);
        Assert.False(plan.IsApproved);
        Assert.True((await _schedule.GetWeekAsync(Week48, Token)).AllowsQualificationShortfall);
        Assert.False((await _schedule.GetWeekAsync(Week49, Token)).AllowsQualificationShortfall);
    }

    [Fact]
    public async Task SetQualificationShortfallAllowedAsync_ClearedOnApprovedPlanWithMissingQualification_RevokesApprovalAndKeepsPlan()
    {
        CoverOnCall(Week48);
        SeedEarlyRequiringEmergency();
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);
        await _approval.ApproveAsync(Week48, Token);

        await _schedule.SetQualificationShortfallAllowedAsync(Week48, false, Token);

        Assert.False(await IsApprovedAsync(Week48));
        Assert.False(Assert.Single(_weekPlans.Stored).AllowsQualificationShortfall);
    }

    [Fact]
    public async Task SetQualificationShortfallAllowedAsync_ClearedOnApprovedPlanWithoutMissingQualification_KeepsApproval()
    {
        CoverOnCall(Week48);
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);
        await _approval.ApproveAsync(Week48, Token);

        await _schedule.SetQualificationShortfallAllowedAsync(Week48, false, Token);

        Assert.True(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task RemoveAsync_QualifiedPersonOfApprovedPlanRemoved_RevokesApproval()
    {
        var anna = CoverOnCall(Week48, _employees.Seed("Anna", Emergency).Id);
        var early = SeedEarlyRequiringEmergency();
        var assignmentIds = Week48.Days.Select(day => _assignments.Seed(anna, early.Id, day).Id).ToList();
        Assert.True((await _approval.ApproveAsync(Week48, Token)).IsSuccess);

        await _schedule.RemoveAsync(assignmentIds[0], Token);

        Assert.False(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task RemoveAsync_MissingQualificationAllowed_KeepsApprovalAndSetting()
    {
        var anna = CoverOnCall(Week48, _employees.Seed("Anna", Emergency).Id);
        var early = SeedEarlyRequiringEmergency();
        var assignmentIds = Week48.Days.Select(day => _assignments.Seed(anna, early.Id, day).Id).ToList();
        await _schedule.SetQualificationShortfallAllowedAsync(Week48, true, Token);
        await _approval.ApproveAsync(Week48, Token);

        await _schedule.RemoveAsync(assignmentIds[0], Token);

        Assert.True(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task UpdateAsync_EmployeeLosesQualification_RevokesApproval()
    {
        var anna = CoverOnCall(Week48, _employees.Seed("Anna", Emergency).Id);
        var early = SeedEarlyRequiringEmergency();
        foreach (var day in Week48.Days)
        {
            _assignments.Seed(anna, early.Id, day);
        }

        Assert.True((await _approval.ApproveAsync(Week48, Token)).IsSuccess);

        var result = await _employeeService.UpdateAsync(anna, "Anna", [], Token);

        Assert.True(result.IsSuccess);
        Assert.False(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task UpdateAsync_ShiftTypeGetsRequirement_RevokesApproval()
    {
        CoverOnCall(Week48);
        var early = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 1);
        Assert.True((await _approval.ApproveAsync(Week48, Token)).IsSuccess);

        await _shiftTypeService.UpdateAsync(early.Id, "Frühdienst", Six, Fourteen, 1, [new QualificationRequirement(Emergency, 1)], Token);

        Assert.False(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task CreateAsync_ShiftTypeWithRequirement_RevokesApproval()
    {
        CoverOnCall(Week48);
        Assert.True((await _approval.ApproveAsync(Week48, Token)).IsSuccess);

        var result = await _shiftTypeService.CreateAsync(
            "Frühdienst", Six, Fourteen, 1, [new QualificationRequirement(Emergency, 1)], Token);

        Assert.True(result.IsSuccess);
        Assert.False(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task CreateAsync_ShiftTypeWithoutRequirement_KeepsApproval()
    {
        CoverOnCall(Week48);
        Assert.True((await _approval.ApproveAsync(Week48, Token)).IsSuccess);

        await _shiftTypeService.CreateAsync("Frühdienst", Six, Fourteen, 1, Token);

        Assert.True(await IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task CreateAsync_Employee_SavesWithoutTransaction()
    {
        var result = await _employeeService.CreateAsync("Anna", [], Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(0, _unitOfWork.TransactionCount);
    }

    private Guid CoverOnCall(IsoWeek week, Guid? employeeId = null)
    {
        var onCallEmployee = employeeId ?? _employees.Seed("Paul").Id;
        foreach (var day in week.Days)
        {
            _assignments.Seed(onCallEmployee, ShiftType.OnCallId, day);
        }

        return onCallEmployee;
    }

    private ShiftType SeedEarlyRequiringEmergency()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 1);
        early.Update("Frühdienst", Six, Fourteen, 1, [new QualificationRequirement(Emergency, 1)]);
        return early;
    }

    private async Task<bool> IsApprovedAsync(IsoWeek week) =>
        (await _weekPlans.GetByWeekAsync(week, Token))?.IsApproved ?? false;
}
