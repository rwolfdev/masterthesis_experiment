using Microsoft.Data.Sqlite;

namespace DutyRoster.Infrastructure.Persistence;

/// <summary>
/// Prepares SQLite connection strings for use by the application.
/// </summary>
public static class SqliteConnectionStrings
{
    private const string InMemoryDataSource = ":memory:";

    /// <summary>
    /// Resolves a relative database file path against <paramref name="basePath"/> and creates
    /// the directory of the database file if it does not exist yet.
    /// </summary>
    /// <param name="connectionString">The configured SQLite connection string.</param>
    /// <param name="basePath">The directory that relative database file paths refer to.</param>
    /// <returns>The connection string with an absolute database file path.</returns>
    /// <exception cref="ArgumentException">The connection string has no data source.</exception>
    public static string ResolveDatabaseFile(string connectionString, string basePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(basePath);

        var builder = new SqliteConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource))
        {
            throw new ArgumentException("The SQLite connection string has no data source.", nameof(connectionString));
        }

        if (IsInMemory(builder))
        {
            return builder.ConnectionString;
        }

        // Relative paths would otherwise depend on the working directory of the process.
        var databaseFile = Path.GetFullPath(builder.DataSource, basePath);
        var directory = Path.GetDirectoryName(databaseFile);
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
        }

        builder.DataSource = databaseFile;
        return builder.ConnectionString;
    }

    private static bool IsInMemory(SqliteConnectionStringBuilder builder) =>
        builder.Mode == SqliteOpenMode.Memory
        || string.Equals(builder.DataSource, InMemoryDataSource, StringComparison.OrdinalIgnoreCase);
}
