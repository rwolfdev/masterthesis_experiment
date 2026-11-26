using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored week plans. Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IWeekPlanRepository
{
    /// <summary>
    /// Loads the plan of a week; changes to it are tracked.
    /// </summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The plan, or <see langword="null"/> if none is stored; then the week counts as not approved.</returns>
    Task<WeekPlan?> GetByWeekAsync(IsoWeek week, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads all approved plans; changes to them are tracked.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The approved plans in no particular order.</returns>
    Task<IReadOnlyList<WeekPlan>> GetApprovedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new plan; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="plan">The new plan.</param>
    void Add(WeekPlan plan);
}
