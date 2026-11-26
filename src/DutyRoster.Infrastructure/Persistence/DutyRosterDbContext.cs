using DutyRoster.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence;

/// <summary>
/// The EF Core database context of the duty roster application (SQLite). It is also the unit of work
/// shared by the repositories of one scope.
/// </summary>
/// <param name="options">The options configured for this context.</param>
public sealed class DutyRosterDbContext(DbContextOptions<DutyRosterDbContext> options) : DbContext(options), IUnitOfWork
{
    /// <inheritdoc />
    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Disposing the transaction without commit rolls it back.
        var transaction = await Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            await operation(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // Each entity is mapped by its own IEntityTypeConfiguration<T> in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DutyRosterDbContext).Assembly);
    }
}
