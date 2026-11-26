using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored shift types, including the system-defined on-call duty.
/// Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IShiftTypeRepository
{
    /// <summary>
    /// Loads all shift types.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All shift types in no particular order.</returns>
    Task<IReadOnlyList<ShiftType>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a shift type by its id; changes to it are tracked.
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The shift type, or <see langword="null"/> if none exists with this id.</returns>
    Task<ShiftType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new shift type; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="shiftType">The new shift type.</param>
    void Add(ShiftType shiftType);
}
