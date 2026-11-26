using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Tests.Scheduling;

public sealed class WeekPlanTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);

    private static readonly CheckResult NoViolations = new([]);
    private static readonly CheckResult OnlyShortfall =
        new([], [new StaffingShortfall(Monday, Guid.Parse("0193a000-0000-7000-8000-0000000000b1"), 0, 2)]);
    private static readonly CheckResult OnCallGap = new([new Violation(RuleKind.OnCallCoverage, Monday, [], [])]);
    private static readonly CheckResult RuleViolation =
        new([new Violation(RuleKind.DoubleBooking, Monday, [Guid.Parse("0193a000-0000-7000-8000-000000000001")], [])]);

    [Fact]
    public void Create_Week_ReturnsNotApprovedPlanForWeek()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.NotEqual(Guid.Empty, plan.Id);
        Assert.Equal(Week48, plan.Week);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Approve_NoViolations_ApprovesPlan()
    {
        var plan = WeekPlan.Create(Week48);

        var result = plan.Approve(NoViolations);

        Assert.True(result.IsSuccess);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Approve_OnlyShortfall_ApprovesPlan()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.True(plan.Approve(OnlyShortfall).IsSuccess);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Approve_RuleViolation_FailsAndStaysNotApproved()
    {
        var plan = WeekPlan.Create(Week48);

        var result = plan.Approve(RuleViolation);

        Assert.Equal(WeekPlanErrors.HasViolations, result.Error);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Approve_OnCallGap_FailsAndStaysNotApproved()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.Equal(WeekPlanErrors.HasViolations, plan.Approve(OnCallGap).Error);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Approve_AlreadyApproved_StaysApproved()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);

        Assert.True(plan.Approve(NoViolations).IsSuccess);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Approve_ApprovedPlanNowWithViolation_FailsAndKeepsStatus()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);

        Assert.True(plan.Approve(RuleViolation).IsFailure);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_ApprovedPlanWithViolation_LosesApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);

        var revoked = plan.Revalidate(RuleViolation);

        Assert.True(revoked);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_ApprovedPlanWithOnCallGap_LosesApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);

        Assert.True(plan.Revalidate(OnCallGap));
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_ApprovedPlanWithOnlyShortfall_StaysApproved()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);

        Assert.False(plan.Revalidate(OnlyShortfall));
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_NotApprovedPlanWithoutViolations_StaysNotApproved()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoViolations);
        plan.Revalidate(RuleViolation);

        var revoked = plan.Revalidate(NoViolations);

        Assert.False(revoked);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_NotApprovedPlanWithViolation_ReportsNoChange()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.False(plan.Revalidate(RuleViolation));
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Create_NullWeek_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => WeekPlan.Create(null!));
    }

    [Fact]
    public void Approve_NullCheckResult_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => WeekPlan.Create(Week48).Approve(null!));
    }

    [Fact]
    public void Revalidate_NullCheckResult_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => WeekPlan.Create(Week48).Revalidate(null!));
    }
}
