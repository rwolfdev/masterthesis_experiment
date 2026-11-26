using DutyRoster.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddInfrastructure_ConnectionString_RegistersSqliteDbContext()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();

        Assert.True(dbContext.Database.IsSqlite());
        Assert.Equal(":memory:", dbContext.Database.GetDbConnection().DataSource);
    }

    [Fact]
    public async Task ApplyMigrationsAsync_NoDatabase_CreatesDatabaseFile()
    {
        using var directory = new TestDirectory(nameof(ApplyMigrationsAsync_NoDatabase_CreatesDatabaseFile));
        var connectionString = SqliteConnectionStrings.ResolveDatabaseFile("Data Source=test.db", directory.Path);
        await using var provider = new ServiceCollection()
            .AddInfrastructure(connectionString)
            .BuildServiceProvider();

        await provider.ApplyMigrationsAsync(TestContext.Current.CancellationToken);

        Assert.True(File.Exists(Path.Combine(directory.Path, "test.db")));
    }

    [Fact]
    public async Task ApplyMigrationsAsync_AfterRun_LeavesNoPendingMigrations()
    {
        using var directory = new TestDirectory(nameof(ApplyMigrationsAsync_AfterRun_LeavesNoPendingMigrations));
        var connectionString = SqliteConnectionStrings.ResolveDatabaseFile("Data Source=test.db", directory.Path);
        await using var provider = new ServiceCollection()
            .AddInfrastructure(connectionString)
            .BuildServiceProvider();

        await provider.ApplyMigrationsAsync(TestContext.Current.CancellationToken);

        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();
        var pending = await dbContext.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken);
        Assert.Empty(pending);
        Assert.False(dbContext.Database.HasPendingModelChanges());
    }
}
