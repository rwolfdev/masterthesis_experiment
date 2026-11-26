using DutyRoster.Domain.Common;
using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The plan of one ISO week; it holds only the approval status (section 4.3 of the architecture). A week without
/// a stored plan counts as not approved. An approved plan stays editable (K-9) and loses its approval as soon as it
/// has a violation; only a new manual approval restores it (R-1).
/// </summary>
public sealed class WeekPlan
{
    // The week is stored as year and number, so that the database can enforce one plan per week.
    private readonly int _year;
    private readonly int _number;

    private WeekPlan(Guid id, IsoWeek week)
    {
        Id = id;
        _year = week.Year;
        _number = week.Number;
    }

    // Used by EF Core to materialize stored plans.
    private WeekPlan()
    {
    }

    /// <summary>
    /// Gets the identifier of the plan.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the week of the plan.
    /// </summary>
    public IsoWeek Week => IsoWeek.Create(_year, _number).Value;

    /// <summary>
    /// Gets a value indicating whether the plan is approved.
    /// </summary>
    public bool IsApproved { get; private set; }

    /// <summary>
    /// Creates a new, not approved plan for a week with a new identifier.
    /// </summary>
    /// <param name="week">The week.</param>
    /// <returns>The new plan.</returns>
    public static WeekPlan Create(IsoWeek week)
    {
        ArgumentNullException.ThrowIfNull(week);
        return new WeekPlan(Guid.CreateVersion7(), week);
    }

    /// <summary>
    /// Approves the plan if its check result has no violation, including on-call gaps. Understaffing does not
    /// prevent the approval (product spec 3.7). Approving an approved plan again is allowed.
    /// </summary>
    /// <param name="checkResult">The current check result of the week of this plan.</param>
    /// <returns>Success, or <see cref="WeekPlanErrors.HasViolations"/>; then the status is unchanged.</returns>
    public Result Approve(CheckResult checkResult)
    {
        ArgumentNullException.ThrowIfNull(checkResult);
        if (checkResult.HasViolations)
        {
            return Result.Failure(WeekPlanErrors.HasViolations);
        }

        IsApproved = true;
        return Result.Success();
    }

    /// <summary>
    /// Re-evaluates the approval after a change: an approved plan with a violation loses its approval (K-9).
    /// The approval is never granted here, even if the violations have been resolved (R-1).
    /// </summary>
    /// <param name="checkResult">The current check result of the week of this plan.</param>
    /// <returns><see langword="true"/> if the plan lost its approval; otherwise <see langword="false"/>.</returns>
    public bool Revalidate(CheckResult checkResult)
    {
        ArgumentNullException.ThrowIfNull(checkResult);
        if (!IsApproved || !checkResult.HasViolations)
        {
            return false;
        }

        IsApproved = false;
        return true;
    }
}
