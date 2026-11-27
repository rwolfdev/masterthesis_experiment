using DutyRoster.Domain.Qualifications;
using DutyRoster.Domain.Rules;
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
/// Tests the revalidation of approved plans with missing qualifications at the start (US-18 AK 9, R-2).
/// </summary>
public sealed class QualificationApprovalStartupTests : IDisposable
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(), "DutyRoster.Web.Tests", nameof(QualificationApprovalStartupTests), Guid.NewGuid().ToString("N"));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Startup_ApprovedPlanWithMissingQualificationNotAllowed_RevokesApprovalAndKeepsSetting()
    {
        await SeedApprovedWeekWithMissingQualificationAsync(allowed: false);

        using var factory = CreateFactory();

        var plan = await LoadPlanAsync(factory);
        Assert.False(plan.IsApproved);
        Assert.False(plan.AllowsQualificationShortfall);
    }

    [Fact]
    public async Task Startup_ApprovedPlanWithAllowedMissingQualification_KeepsApproval()
    {
        await SeedApprovedWeekWithMissingQualificationAsync(allowed: true);

        using var factory = CreateFactory();

        var plan = await LoadPlanAsync(factory);
        Assert.True(plan.IsApproved);
        Assert.True(plan.AllowsQualificationShortfall);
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

    private static async Task<WeekPlan> LoadPlanAsync(WebApplicationFactory<Program> factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();
        return await context.Set<WeekPlan>().SingleAsync(Token);
    }

    /// <summary>
    /// Stores an approved plan for week 48 whose early shift requires a qualification nobody has, as a database
    /// from before the requirement would contain it. The application start then has to revalidate it.
    /// </summary>
    private async Task SeedApprovedWeekWithMissingQualificationAsync(bool allowed)
    {
        using var factory = CreateFactory();
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>();
        var employee = Domain.Employees.Employee.Create("Anna Berger", []).Value;
        var emergency = Qualification.Create("Notfall").Value;
        var early = ShiftType.CreateWork(
            "Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1, [new QualificationRequirement(emergency.Id, 1)]).Value;
        var plan = WeekPlan.Create(Week48);
        plan.Approve(new CheckResult([]));
        plan.SetQualificationShortfallAllowed(allowed);
        context.AddRange(employee, emergency, early, plan);
        context.AddRange(Week48.Days.Select(day => Assignment.Create(employee.Id, ShiftType.OnCallId, day)));
        await context.SaveChangesAsync(Token);
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:DutyRoster", $"Data Source={Path.Combine(_directory, "test.db")}"));
}
