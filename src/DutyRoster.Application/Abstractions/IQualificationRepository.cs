using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored qualifications. Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IQualificationRepository
{
    /// <summary>
    /// Loads all qualifications.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All qualifications in no particular order.</returns>
    Task<IReadOnlyList<Qualification>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a qualification by its id; changes to it are tracked.
    /// </summary>
    /// <param name="id">The id of the qualification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The qualification, or <see langword="null"/> if none exists with this id.</returns>
    Task<Qualification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new qualification; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="qualification">The new qualification.</param>
    void Add(Qualification qualification);
}
