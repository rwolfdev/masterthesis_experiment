using DutyRoster.Domain.Absences;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored absences. Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IAbsenceRepository
{
    /// <summary>
    /// Loads all absences of an employee.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The absences of the employee in no particular order.</returns>
    Task<IReadOnlyList<Absence>> GetByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads all absences that cover at least one day of the given range.
    /// </summary>
    /// <param name="firstDay">The first day of the range.</param>
    /// <param name="lastDay">The last day of the range, inclusive.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The overlapping absences of all employees in no particular order.</returns>
    Task<IReadOnlyList<Absence>> GetOverlappingAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads an absence by its id; changes to it are tracked.
    /// </summary>
    /// <param name="id">The id of the absence.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The absence, or <see langword="null"/> if none exists with this id.</returns>
    Task<Absence?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new absence; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="absence">The new absence.</param>
    void Add(Absence absence);

    /// <summary>
    /// Removes an absence; it is deleted with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="absence">The absence to remove, as loaded by this repository.</param>
    void Remove(Absence absence);
}
