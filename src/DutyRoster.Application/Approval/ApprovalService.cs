using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Scheduling;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Approval;

/// <summary>
/// The use case "approve a week plan" (US-15). A plan is stored with its first approval; a week without a stored
/// plan counts as not approved (section 4.3 of the architecture).
/// </summary>
/// <param name="weekPlans">The week plan repository.</param>
/// <param name="weekCheck">The rule check of a week.</param>
/// <param name="unitOfWork">The unit of work that persists the changes.</param>
public sealed class ApprovalService(IWeekPlanRepository weekPlans, WeekCheckService weekCheck, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Approves the plan of a week if its current check result has no violation and no on-call gap and, unless the
    /// week allows it, no missing qualification (US-18, R-18). Understaffing does not prevent the approval
    /// (US-15 AK 3).
    /// </summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="WeekPlanErrors.HasViolations"/> or <see cref="WeekPlanErrors.HasQualificationShortfalls"/>;
    /// then nothing is stored.
    /// </returns>
    public async Task<Result> ApproveAsync(IsoWeek week, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(week);

        var checkResult = await weekCheck.CheckWeekAsync(week, cancellationToken).ConfigureAwait(false);
        var stored = await weekPlans.GetByWeekAsync(week, cancellationToken).ConfigureAwait(false);
        var plan = stored ?? WeekPlan.Create(week);

        var approved = plan.Approve(checkResult);
        if (approved.IsFailure)
        {
            return approved;
        }

        if (stored is null)
        {
            weekPlans.Add(plan);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
