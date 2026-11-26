using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Approval;

public sealed class ApprovalServiceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);

    private readonly ApprovalTestContext _context = new();
    private readonly Guid _anna;

    public ApprovalServiceTests()
    {
        _anna = _context.Employees.Seed("Anna Berger").Id;
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ApproveAsync_NoViolations_StoresApprovedPlan()
    {
        _context.CoverOnCall(Week48, _anna);

        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
        var plan = Assert.Single(_context.WeekPlans.Stored);
        Assert.Equal(Week48, plan.Week);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public async Task ApproveAsync_OnCallGap_FailsAndStoresNothing()
    {
        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.Equal(WeekPlanErrors.HasViolations, result.Error);
        Assert.Empty(_context.WeekPlans.Stored);
        Assert.Equal(0, _context.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ApproveAsync_RuleViolation_Fails()
    {
        _context.CoverOnCall(Week48, _anna);
        var early = _context.ShiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _context.Assignments.Seed(_anna, early.Id, Wednesday);
        _context.Assignments.Seed(_anna, early.Id, Wednesday);

        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.Equal(WeekPlanErrors.HasViolations, result.Error);
        Assert.False(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task ApproveAsync_OnlyUnderstaffing_Approves()
    {
        _context.CoverOnCall(Week48, _anna);
        _context.ShiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 3);

        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
        Assert.True(await _context.IsApprovedAsync(Week48));
    }

    [Fact]
    public async Task ApproveAsync_AlreadyApproved_KeepsOnePlan()
    {
        _context.CoverOnCall(Week48, _anna);
        await _context.Approval.ApproveAsync(Week48, Token);

        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
        Assert.Single(_context.WeekPlans.Stored);
    }

    [Fact]
    public async Task ApproveAsync_PlanThatLostApproval_ApprovesStoredPlanAgain()
    {
        _context.CoverOnCall(Week48, _anna);
        await _context.Approval.ApproveAsync(Week48, Token);
        var extra = await _context.Schedule.AssignOnCallAsync(_anna, Wednesday, Token);
        await _context.Schedule.RemoveAsync(extra.Value, Token);

        var result = await _context.Approval.ApproveAsync(Week48, Token);

        Assert.True(result.IsSuccess);
        Assert.True(Assert.Single(_context.WeekPlans.Stored).IsApproved);
    }

    [Fact]
    public async Task GetWeekAsync_ApprovedPlan_ShowsApproved()
    {
        _context.CoverOnCall(Week48, _anna);
        await _context.Approval.ApproveAsync(Week48, Token);

        var week = await _context.Schedule.GetWeekAsync(Week48, Token);

        Assert.True(week.IsApproved);
    }

    [Fact]
    public async Task GetWeekAsync_NoStoredPlan_ShowsNotApproved()
    {
        var week = await _context.Schedule.GetWeekAsync(Week48, Token);

        Assert.False(week.IsApproved);
    }

    [Fact]
    public async Task ApproveAsync_NullWeek_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _context.Approval.ApproveAsync(null!, Token));
    }
}
