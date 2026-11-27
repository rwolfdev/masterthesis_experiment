using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Tests.Scheduling;

public sealed class WeekPlanQualificationTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly Guid ShiftTypeId = Guid.Parse("0193a000-0000-7000-8000-0000000000b1");
    private static readonly Guid QualificationId = Guid.Parse("0193a000-0000-7000-8000-0000000000d1");

    private static readonly CheckResult NoFindings = new([]);
    private static readonly CheckResult OnlyQualificationShortfall =
        new([], [], [new QualificationShortfall(Monday, ShiftTypeId, QualificationId, 0, 1)]);
    private static readonly CheckResult ViolationAndQualificationShortfall =
        new(
            [new Violation(RuleKind.OnCallCoverage, Monday, [], [])],
            [],
            [new QualificationShortfall(Monday, ShiftTypeId, QualificationId, 0, 1)]);

    [Fact]
    public void Create_Week_DoesNotAllowQualificationShortfall()
    {
        Assert.False(WeekPlan.Create(Week48).AllowsQualificationShortfall);
    }

    [Fact]
    public void Approve_QualificationShortfallNotAllowed_ReturnsHasQualificationShortfallsAndStaysNotApproved()
    {
        var plan = WeekPlan.Create(Week48);

        var result = plan.Approve(OnlyQualificationShortfall);

        Assert.Equal(WeekPlanErrors.HasQualificationShortfalls, result.Error);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Approve_QualificationShortfallAllowed_ApprovesPlan()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);

        var result = plan.Approve(OnlyQualificationShortfall);

        Assert.True(result.IsSuccess);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Approve_ViolationWithAllowedQualificationShortfall_ReturnsHasViolations()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);

        var result = plan.Approve(ViolationAndQualificationShortfall);

        Assert.Equal(WeekPlanErrors.HasViolations, result.Error);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Approve_ViolationAndQualificationShortfallNotAllowed_ReturnsHasViolations()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.Equal(WeekPlanErrors.HasViolations, plan.Approve(ViolationAndQualificationShortfall).Error);
    }

    [Fact]
    public void Revalidate_ApprovedPlanGetsQualificationShortfallNotAllowed_LosesApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.Approve(NoFindings);

        var revoked = plan.Revalidate(OnlyQualificationShortfall);

        Assert.True(revoked);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_ApprovedPlanWithAllowedQualificationShortfall_KeepsApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        plan.Approve(OnlyQualificationShortfall);

        var revoked = plan.Revalidate(OnlyQualificationShortfall);

        Assert.False(revoked);
        Assert.True(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_SettingClearedOnApprovedPlanWithQualificationShortfall_LosesApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        plan.Approve(OnlyQualificationShortfall);

        plan.SetQualificationShortfallAllowed(false);
        var revoked = plan.Revalidate(OnlyQualificationShortfall);

        Assert.True(revoked);
        Assert.False(plan.IsApproved);
    }

    [Fact]
    public void Revalidate_ViolationWithAllowedQualificationShortfall_LosesApprovalAndKeepsSetting()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        plan.Approve(OnlyQualificationShortfall);

        var revoked = plan.Revalidate(ViolationAndQualificationShortfall);

        Assert.True(revoked);
        Assert.False(plan.IsApproved);
        Assert.True(plan.AllowsQualificationShortfall);
    }

    [Fact]
    public void Revalidate_NotApprovedPlanWithQualificationShortfall_ReturnsFalse()
    {
        var plan = WeekPlan.Create(Week48);

        Assert.False(plan.Revalidate(OnlyQualificationShortfall));
    }

    [Fact]
    public void SetQualificationShortfallAllowed_Cleared_DoesNotChangeApproval()
    {
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        plan.Approve(OnlyQualificationShortfall);

        plan.SetQualificationShortfallAllowed(false);

        Assert.True(plan.IsApproved);
        Assert.False(plan.AllowsQualificationShortfall);
    }
}
