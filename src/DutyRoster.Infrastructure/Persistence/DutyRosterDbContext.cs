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
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // Each entity is mapped by its own IEntityTypeConfiguration<T> in this assembly.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DutyRosterDbContext).Assembly);
    }
}
