using DutyRoster.Domain.Common;
using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The plan of one ISO week; it holds only the approval status and the setting "allow missing qualifications"
/// (section 4.3 of the architecture, R-17). A week without a stored plan counts as not approved and does not
/// allow missing qualifications. An approved plan stays editable (K-9) and loses its approval as soon as it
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
    /// Gets a value indicating whether the week allows missing qualifications, so that they do not prevent the
    /// approval (CR-7). Violations and on-call gaps still do.
    /// </summary>
    public bool AllowsQualificationShortfall { get; private set; }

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
    /// Approves the plan if its check result has no violation, including on-call gaps, and – unless the week allows
    /// it – no missing qualification (R-18). Understaffing does not prevent the approval (product spec 3.7).
    /// Approving an approved plan again is allowed.
    /// </summary>
    /// <param name="checkResult">The current check result of the week of this plan.</param>
    /// <returns>
    /// Success, or <see cref="WeekPlanErrors.HasViolations"/> (also if qualifications are missing as well) or
    /// <see cref="WeekPlanErrors.HasQualificationShortfalls"/>; then the status is unchanged.
    /// </returns>
    public Result Approve(CheckResult checkResult)
    {
        ArgumentNullException.ThrowIfNull(checkResult);
        if (checkResult.HasViolations)
        {
            return Result.Failure(WeekPlanErrors.HasViolations);
        }

        if (HasBlockingQualificationShortfalls(checkResult))
        {
            return Result.Failure(WeekPlanErrors.HasQualificationShortfalls);
        }

        IsApproved = true;
        return Result.Success();
    }

    /// <summary>
    /// Sets or clears the setting "allow missing qualifications" of the week (CR-7). The approval is not changed
    /// here; clearing the setting takes effect with the next <see cref="Revalidate"/> (R-18).
    /// </summary>
    /// <param name="allowed">Whether missing qualifications are allowed.</param>
    public void SetQualificationShortfallAllowed(bool allowed) => AllowsQualificationShortfall = allowed;

    /// <summary>
    /// Re-evaluates the approval after a change: an approved plan with a violation, or with a missing qualification
    /// that the week does not allow, loses its approval (K-9, CR-8). The approval is never granted here, even if the
    /// cause has been resolved (R-1); the setting of the week stays as it is (CR-7).
    /// </summary>
    /// <param name="checkResult">The current check result of the week of this plan.</param>
    /// <returns><see langword="true"/> if the plan lost its approval; otherwise <see langword="false"/>.</returns>
    public bool Revalidate(CheckResult checkResult)
    {
        ArgumentNullException.ThrowIfNull(checkResult);
        if (!IsApproved || (!checkResult.HasViolations && !HasBlockingQualificationShortfalls(checkResult)))
        {
            return false;
        }

        IsApproved = false;
        return true;
    }

    private bool HasBlockingQualificationShortfalls(CheckResult checkResult) =>
        checkResult.HasQualificationShortfalls && !AllowsQualificationShortfall;
}
