using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class WeekPlanRepositoryTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetByWeekAsync_StoredPlans_ReturnsPlanOfWeek()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await AddAsync(database, Approved(Week48));
        await AddAsync(database, WeekPlan.Create(Week48.Next));

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByWeekAsync(Week48, Token);

        Assert.NotNull(loaded);
        Assert.Equal(Week48, loaded.Week);
        Assert.True(loaded.IsApproved);
    }

    [Fact]
    public async Task GetByWeekAsync_NoPlanForWeek_ReturnsNull()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await AddAsync(database, WeekPlan.Create(Week48.Next));

        await using var readContext = database.CreateContext();

        Assert.Null(await CreateRepository(readContext).GetByWeekAsync(Week48, Token));
    }

    [Fact]
    public async Task GetApprovedAsync_ApprovedAndNotApprovedPlans_ReturnsOnlyApproved()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await AddAsync(database, Approved(Week48));
        await AddAsync(database, WeekPlan.Create(Week48.Next));

        await using var readContext = database.CreateContext();
        var approved = await CreateRepository(readContext).GetApprovedAsync(Token);

        Assert.Equal(Week48, Assert.Single(approved).Week);
    }

    [Fact]
    public async Task GetApprovedAsync_ChangedPlan_IsTrackedAndSaved()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await AddAsync(database, Approved(Week48));
        await using (var context = database.CreateContext())
        {
            var plan = Assert.Single(await CreateRepository(context).GetApprovedAsync(Token));
            plan.Revalidate(new CheckResult([new Violation(RuleKind.OnCallCoverage, Week48.Monday, [], [])]));
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();

        Assert.Empty(await CreateRepository(readContext).GetApprovedAsync(Token));
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_OperationSucceeds_CommitsAllSaves()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            await context.ExecuteInTransactionAsync(
                async token =>
                {
                    CreateRepository(context).Add(WeekPlan.Create(Week48));
                    await context.SaveChangesAsync(token);
                    CreateRepository(context).Add(WeekPlan.Create(Week48.Next));
                    await context.SaveChangesAsync(token);
                },
                Token);
        }

        await using var readContext = database.CreateContext();

        Assert.Equal(2, await readContext.Set<WeekPlan>().CountAsync(Token));
    }

    [Fact]
    public async Task ExecuteInTransactionAsync_OperationThrowsAfterSave_RollsBackSave()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => context.ExecuteInTransactionAsync(
                async token =>
                {
                    CreateRepository(context).Add(WeekPlan.Create(Week48));
                    await context.SaveChangesAsync(token);
                    throw new InvalidOperationException("Simulated failure after the first save.");
                },
                Token));
        }

        await using var readContext = database.CreateContext();

        Assert.Equal(0, await readContext.Set<WeekPlan>().CountAsync(Token));
    }

    private static WeekPlanRepository CreateRepository(DutyRosterDbContext context) => new(context);

    private static WeekPlan Approved(IsoWeek week)
    {
        var plan = WeekPlan.Create(week);
        plan.Approve(new CheckResult([]));
        return plan;
    }

    private static async Task AddAsync(InMemoryDatabase database, WeekPlan plan)
    {
        await using var context = database.CreateContext();
        CreateRepository(context).Add(plan);
        await context.SaveChangesAsync(Token);
    }
}
