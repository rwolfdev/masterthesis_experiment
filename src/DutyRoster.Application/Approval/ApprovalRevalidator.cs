using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Scheduling;

namespace DutyRoster.Application.Approval;

/// <summary>
/// Re-evaluates all approved plans after a change and revokes the approval of plans that now have a violation
/// (K-9). All approved plans are checked instead of computing the affected weeks, so changes to shift types (A-9),
/// absences across weeks and assignments of neighboring weeks (A-4) are covered without special cases (E-6).
/// </summary>
/// <param name="weekPlans">The week plan repository.</param>
/// <param name="weekCheck">The rule check of a week.</param>
/// <param name="unitOfWork">The unit of work that persists the changes.</param>
public sealed class ApprovalRevalidator(IWeekPlanRepository weekPlans, WeekCheckService weekCheck, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Saves the pending changes of the current use case, re-evaluates all approved plans against the saved data
    /// and saves the revoked approvals, all in one transaction (R-14). Changing use cases call this method instead
    /// of <see cref="IUnitOfWork.SaveChangesAsync"/>; the application start calls it after the migration (R-2).
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the changes are committed.</returns>
    public Task SaveChangesAndRevalidateAsync(CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                // The rule check queries the store, which shows added and removed entries only after saving.
                await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
                if (await RevalidateApprovedPlansAsync(token).ConfigureAwait(false))
                {
                    await unitOfWork.SaveChangesAsync(token).ConfigureAwait(false);
                }
            },
            cancellationToken);

    private async Task<bool> RevalidateApprovedPlansAsync(CancellationToken cancellationToken)
    {
        var anyRevoked = false;
        foreach (var plan in await weekPlans.GetApprovedAsync(cancellationToken).ConfigureAwait(false))
        {
            var checkResult = await weekCheck.CheckWeekAsync(plan.Week, cancellationToken).ConfigureAwait(false);
            anyRevoked |= plan.Revalidate(checkResult);
        }

        return anyRevoked;
    }
}
