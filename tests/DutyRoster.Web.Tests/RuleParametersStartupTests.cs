using DutyRoster.Domain.Rules;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests;

public sealed class RuleParametersStartupTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(RuleParametersStartupTests), Guid.NewGuid().ToString("N"));

    [Fact]
    public void Startup_DefaultConfiguration_ProvidesStandardParameters()
    {
        using var factory = CreateFactory(new Dictionary<string, string>());

        var parameters = factory.Services.GetRequiredService<RuleParameters>();

        Assert.Equal(TimeSpan.FromHours(11), parameters.MinimumRest);
        Assert.Equal(TimeSpan.FromHours(10), parameters.MaximumDailyWorkingTime);
    }

    [Fact]
    public void Startup_ChangedConfiguration_ProvidesChangedParameters()
    {
        using var factory = CreateFactory(new Dictionary<string, string>
        {
            ["Scheduling:MinimumRest"] = "09:00:00",
            ["Scheduling:MaximumDailyWorkingTime"] = "12:30:00",
        });

        var parameters = factory.Services.GetRequiredService<RuleParameters>();

        Assert.Equal(TimeSpan.FromHours(9), parameters.MinimumRest);
        Assert.Equal(new TimeSpan(12, 30, 0), parameters.MaximumDailyWorkingTime);
    }

    [Fact]
    public void Startup_ParameterMissing_Fails()
    {
        using var factory = CreateFactory(new Dictionary<string, string>
        {
            ["Scheduling:MinimumRest"] = string.Empty,
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Services);

        Assert.Contains("Scheduling:MinimumRest", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Startup_ParameterNotPositive_Fails()
    {
        using var factory = CreateFactory(new Dictionary<string, string>
        {
            ["Scheduling:MaximumDailyWorkingTime"] = "00:00:00",
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.Services);

        Assert.Contains("Scheduling:MaximumDailyWorkingTime", exception.Message, StringComparison.Ordinal);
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

    private WebApplicationFactory<Program> CreateFactory(Dictionary<string, string> settings) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DutyRoster", $"Data Source={Path.Combine(_directory, "test.db")}");
            foreach (var (key, value) in settings)
            {
                builder.UseSetting(key, value);
            }
        });
}
