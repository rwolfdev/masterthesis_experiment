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

    /// <summary>
    /// Runs an operation in one database transaction, so that several saves within it are committed together or
    /// not at all. The transaction is rolled back if the operation throws.
    /// </summary>
    /// <param name="operation">The operation; it receives the cancellation token.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the transaction is committed.</returns>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}
