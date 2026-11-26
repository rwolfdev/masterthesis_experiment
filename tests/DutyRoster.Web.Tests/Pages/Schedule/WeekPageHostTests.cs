using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests.Pages.Schedule;

/// <summary>
/// Tests of the week view that need control over the host: a fixed clock or a restart on the same database.
/// </summary>
public sealed class WeekPageHostTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(WeekPageHostTests), Guid.NewGuid().ToString("N"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSchedule_WithoutWeek_RedirectsToCurrentWeek()
    {
        using var factory = CreateFactory(new FixedTimeProvider(new DateTimeOffset(2027, 1, 2, 12, 0, 0, TimeSpan.Zero)));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/Schedule", UriKind.Relative), Token);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Schedule/2026/53", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task GetWeek_AfterRestart_StillShowsAssignment()
    {
        string shiftTypeId;
        using (var factory = CreateFactory())
        using (var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }))
        {
            shiftTypeId = await WeekPageTests.CreateShiftTypeAsync(client, "Frühdienst", "06:00", "14:00");
            var employeeId = await WeekPageTests.CreateEmployeeAsync(client, "Anna Berger");
            (await WeekPageTests.AssignAsync(client, "/Schedule/2026/48", employeeId, shiftTypeId, "2026-11-25")).Dispose();
        }

        using var restarted = CreateFactory();
        using var restartedClient = restarted.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var html = await TestApplication.GetHtmlAsync(restartedClient, "/Schedule/2026/48");

        Assert.Contains("<span>Anna Berger</span>", WeekPageTests.Cell(html, shiftTypeId, "2026-11-25"), StringComparison.Ordinal);
    }

    public void Dispose()
    {
        // Pooled SQLite connections keep the database file open.
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private WebApplicationFactory<Program> CreateFactory(TimeProvider? timeProvider = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DutyRoster", $"Data Source={Path.Combine(_directory, "test.db")}");
            if (timeProvider is not null)
            {
                builder.ConfigureTestServices(services => services.AddSingleton(timeProvider));
            }
        });

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
