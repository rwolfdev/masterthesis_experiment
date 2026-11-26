using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored assignments. Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IAssignmentRepository
{
    /// <summary>
    /// Loads all assignments whose day lies in the given range.
    /// </summary>
    /// <param name="firstDay">The first day of the range.</param>
    /// <param name="lastDay">The last day of the range, inclusive.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The assignments in the range in no particular order.</returns>
    Task<IReadOnlyList<Assignment>> GetByDateRangeAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads an assignment by its id; changes to it are tracked.
    /// </summary>
    /// <param name="id">The id of the assignment.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The assignment, or <see langword="null"/> if none exists with this id.</returns>
    Task<Assignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new assignment; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="assignment">The new assignment.</param>
    void Add(Assignment assignment);

    /// <summary>
    /// Removes an assignment; it is deleted with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="assignment">The assignment to remove, as loaded by this repository.</param>
    void Remove(Assignment assignment);
}
