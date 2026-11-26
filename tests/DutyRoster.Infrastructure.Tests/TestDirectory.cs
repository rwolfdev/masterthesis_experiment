using Microsoft.Data.Sqlite;

namespace DutyRoster.Infrastructure.Tests;

/// <summary>
/// A fixed, per-test directory below the system temp path that is emptied before and after use.
/// </summary>
internal sealed class TestDirectory : IDisposable
{
    public TestDirectory(string name)
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "DutyRoster.Infrastructure.Tests", name);
        Delete();
    }

    public string Path { get; }

    public void Dispose() => Delete();

    private void Delete()
    {
        // Pooled SQLite connections keep the database file open.
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}
