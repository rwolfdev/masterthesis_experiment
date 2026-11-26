using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace DutyRoster.Web.Tests.Pages;

public sealed class IndexPageTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(IndexPageTests), Guid.NewGuid().ToString("N"));

    private readonly WebApplicationFactory<Program> _factory;

    public IndexPageTests()
    {
        var databaseFile = Path.Combine(_directory, "test.db");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:DutyRoster", $"Data Source={databaseFile}"));
    }

    [Fact]
    public async Task Get_Root_ReturnsGermanStartPage()
    {
        using var client = _factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains("<html lang=\"de\">", html, StringComparison.Ordinal);
        Assert.Contains("Willkommen im Dienstplantool", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Dienstplan")]
    [InlineData("Mitarbeitende")]
    [InlineData("Qualifikationen")]
    [InlineData("Schichttypen")]
    public async Task Get_Root_ShowsNavigationEntry(string entry)
    {
        using var client = _factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains($">{entry}</a>", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/css/site.css", "text/css")]
    [InlineData("/js/alpine.min.js", "text/javascript")]
    public async Task Get_FrontendAsset_IsServed(string path, string contentType)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_StyleSheet_ContainsDaisyUiComponents()
    {
        using var client = _factory.CreateClient();

        var css = await client.GetStringAsync(new Uri("/css/site.css", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Contains(".navbar", css, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        _factory.Dispose();

        // Pooled SQLite connections keep the database file open.
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
