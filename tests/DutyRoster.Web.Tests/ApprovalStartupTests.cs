using DutyRoster.Application.Approval;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Web.Tests;

/// <summary>
/// Tests the approval status across restarts on the same database (US-15 AK 6) and the revalidation of approved
/// plans at the start with changed rule parameters (R-2).
/// </summary>
public sealed class ApprovalStartupTests : IDisposable
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(ApprovalStartupTests), Guid.NewGuid().ToString("N"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Startup_SameConfiguration_KeepsApproval()
    {
        await SeedApprovedWeekAsync();

        using var factory = CreateFactory(new Dictionary<string, string>());

        Assert.True(await IsApprovedAsync(factory));
    }

    [Fact]
    public async Task Startup_LongerMinimumRestCausesViolation_RevokesApproval()
    {
        await SeedApprovedWeekAsync();

        // The seeded week has 12 h rest between Tuesday and Wednesday.
        using var factory = CreateFactory(new Dictionary<string, string> { ["Scheduling:MinimumRest"] = "13:00:00" });

        Assert.False(await IsApprovedAsync(factory));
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

    private static async Task<bool> IsApprovedAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();
        return (await context.Set<WeekPlan>().SingleAsync(Token)).IsApproved;
    }

    /// <summary>
    /// Starts the application once with the standard parameters and approves week 48: one on-call duty per day,
    /// a late shift ending Tuesday 20:00 and an early shift beginning Wednesday 08:00 (12 h rest).
    /// </summary>
    private async Task SeedApprovedWeekAsync()
    {
        using var factory = CreateFactory(new Dictionary<string, string>());
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();
        var anna = Employee.Create("Anna Berger", []).Value;
        var late = ShiftType.CreateWork("Spätdienst", new TimeOnly(12, 0), new TimeOnly(20, 0), 1).Value;
        var early = ShiftType.CreateWork("Frühdienst", new TimeOnly(8, 0), new TimeOnly(16, 0), 1).Value;
        context.AddRange(anna, late, early);
        context.AddRange(Week48.Days.Select(day => Assignment.Create(anna.Id, ShiftType.OnCallId, day)));
        context.Add(Assignment.Create(anna.Id, late.Id, new DateOnly(2026, 11, 24)));
        context.Add(Assignment.Create(anna.Id, early.Id, new DateOnly(2026, 11, 25)));
        await context.SaveChangesAsync(Token);

        var approved = await scope.ServiceProvider.GetRequiredService<ApprovalService>().ApproveAsync(Week48, Token);

        Assert.True(approved.IsSuccess);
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
