using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests;

/// <summary>
/// The web application with its own SQLite database file, deleted on dispose.
/// </summary>
internal sealed partial class TestApplication : IDisposable
{
    private readonly string _directory;
    private readonly WebApplicationFactory<Program> _factory;

    public TestApplication()
        : this(_ => { })
    {
    }

    /// <summary>
    /// Creates the application with additional services, e.g. rules for tests.
    /// </summary>
    public TestApplication(Action<IServiceCollection> configureServices)
    {
        _directory = Path.Combine(Path.GetTempPath(), "DutyRoster.Web.Tests", Guid.NewGuid().ToString("N"));
        var databaseFile = Path.Combine(_directory, "test.db");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder
                .UseSetting("ConnectionStrings:DutyRoster", $"Data Source={databaseFile}")
                .ConfigureServices(configureServices));
    }

    /// <summary>
    /// Creates a client that keeps cookies (antiforgery) and does not follow redirects.
    /// </summary>
    public HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>
    /// Gets a page and returns its HTML with entities decoded, so German text can be compared directly.
    /// </summary>
    public static async Task<string> GetHtmlAsync(HttpClient client, string path)
    {
        var html = await client.GetStringAsync(new Uri(path, UriKind.Relative), TestContext.Current.CancellationToken);
        return WebUtility.HtmlDecode(html);
    }

    /// <summary>
    /// Reads the antiforgery token from the form on <paramref name="formPath"/> and posts the fields to it.
    /// </summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client, string formPath, IDictionary<string, string> fields)
    {
        var form = await client.GetStringAsync(new Uri(formPath, UriKind.Relative), TestContext.Current.CancellationToken);
        var token = AntiforgeryTokenPattern().Match(form).Groups["token"].Value;
        using var content = new FormUrlEncodedContent(
            fields.Append(new KeyValuePair<string, string>("__RequestVerificationToken", token)));
        return await client.PostAsync(new Uri(formPath, UriKind.Relative), content, TestContext.Current.CancellationToken);
    }

    public static async Task<string> ReadHtmlAsync(HttpResponseMessage response) =>
        WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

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

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<token>[^\"]+)\"")]
    private static partial Regex AntiforgeryTokenPattern();
}
