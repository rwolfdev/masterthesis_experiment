using DutyRoster.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Tests.Persistence;

/// <summary>
/// A migrated SQLite in-memory database that lives as long as this instance keeps its connection open.
/// Each <see cref="CreateContext"/> call returns a fresh context, so reads after a save hit the database.
/// </summary>
internal sealed class InMemoryDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private InMemoryDatabase()
    {
    }

    public static async Task<InMemoryDatabase> CreateAsync(CancellationToken cancellationToken)
    {
        var database = new InMemoryDatabase();
        await database._connection.OpenAsync(cancellationToken);
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync(cancellationToken);
        return database;
    }

    public DutyRosterDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<DutyRosterDbContext>().UseSqlite(_connection).Options);

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
