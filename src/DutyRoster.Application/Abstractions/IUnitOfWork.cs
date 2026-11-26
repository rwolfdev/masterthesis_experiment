namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Persists all changes made through the repositories of the current scope in one transaction.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Saves all pending changes.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The number of written entries.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
