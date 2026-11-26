using DutyRoster.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace DutyRoster.Infrastructure.Tests.Persistence;

public sealed class SqliteConnectionStringsTests
{
    [Fact]
    public void ResolveDatabaseFile_RelativePath_ResolvesAgainstBasePath()
    {
        using var directory = new TestDirectory(nameof(ResolveDatabaseFile_RelativePath_ResolvesAgainstBasePath));

        var result = SqliteConnectionStrings.ResolveDatabaseFile("Data Source=App_Data/test.db", directory.Path);

        var expected = Path.Combine(directory.Path, "App_Data", "test.db");
        Assert.Equal(expected, new SqliteConnectionStringBuilder(result).DataSource);
    }

    [Fact]
    public void ResolveDatabaseFile_MissingDirectory_CreatesDirectory()
    {
        using var directory = new TestDirectory(nameof(ResolveDatabaseFile_MissingDirectory_CreatesDirectory));

        SqliteConnectionStrings.ResolveDatabaseFile("Data Source=App_Data/test.db", directory.Path);

        Assert.True(Directory.Exists(Path.Combine(directory.Path, "App_Data")));
    }

    [Fact]
    public void ResolveDatabaseFile_AbsolutePath_KeepsPath()
    {
        using var directory = new TestDirectory(nameof(ResolveDatabaseFile_AbsolutePath_KeepsPath));
        var databaseFile = Path.Combine(directory.Path, "data", "test.db");

        var result = SqliteConnectionStrings.ResolveDatabaseFile($"Data Source={databaseFile}", Path.GetTempPath());

        Assert.Equal(databaseFile, new SqliteConnectionStringBuilder(result).DataSource);
    }

    [Theory]
    [InlineData("Data Source=:memory:")]
    [InlineData("Data Source=shared;Mode=Memory;Cache=Shared")]
    public void ResolveDatabaseFile_InMemoryDatabase_KeepsDataSource(string connectionString)
    {
        var result = SqliteConnectionStrings.ResolveDatabaseFile(connectionString, Path.GetTempPath());

        Assert.Equal(
            new SqliteConnectionStringBuilder(connectionString).DataSource,
            new SqliteConnectionStringBuilder(result).DataSource);
    }

    [Fact]
    public void ResolveDatabaseFile_NoDataSource_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(
            () => SqliteConnectionStrings.ResolveDatabaseFile("Cache=Shared", Path.GetTempPath()));
    }
}
