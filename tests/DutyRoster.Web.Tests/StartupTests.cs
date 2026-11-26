using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DutyRoster.Web.Tests;

public sealed class StartupTests
{
    [Fact]
    public void Startup_ConfiguredDatabaseMissing_CreatesDatabaseFile()
    {
        var directory = Path.Combine(Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(Startup_ConfiguredDatabaseMissing_CreatesDatabaseFile));
        var databaseFile = Path.Combine(directory, "App_Data", "test.db");
        DeleteDirectory(directory);

        try
        {
            using (var factory = CreateFactory($"Data Source={databaseFile}"))
            {
                _ = factory.Services;
            }

            Assert.True(File.Exists(databaseFile));
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public void Startup_ConnectionStringMissing_Fails()
    {
        using var factory = CreateFactory(string.Empty);

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Services);

        Assert.Contains("ConnectionStrings:DutyRoster", exception.Message, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<Program> CreateFactory(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:DutyRoster", connectionString));

    private static void DeleteDirectory(string directory)
    {
        // Pooled SQLite connections keep the database file open.
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
