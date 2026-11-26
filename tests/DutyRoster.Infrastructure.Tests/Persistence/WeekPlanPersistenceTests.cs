using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Tests.Persistence;

public sealed class WeekPlanPersistenceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Save_ApprovedPlan_CanBeLoadedWithWeekAndStatus()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var plan = WeekPlan.Create(Week48);
        plan.Approve(new CheckResult([]));
        await using (var context = database.CreateContext())
        {
            context.Add(plan);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.Set<WeekPlan>().SingleAsync(Token);

        Assert.Equal(plan.Id, loaded.Id);
        Assert.Equal(Week48, loaded.Week);
        Assert.True(loaded.IsApproved);
    }

    [Fact]
    public async Task Save_ChangedStatus_IsStored()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var plan = WeekPlan.Create(Week48);
        plan.Approve(new CheckResult([]));
        await using (var context = database.CreateContext())
        {
            context.Add(plan);
            await context.SaveChangesAsync(Token);
        }

        await using (var context = database.CreateContext())
        {
            var tracked = await context.Set<WeekPlan>().SingleAsync(Token);
            tracked.Revalidate(new CheckResult([new Violation(RuleKind.OnCallCoverage, Week48.Monday, [], [])]));
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.False((await readContext.Set<WeekPlan>().SingleAsync(Token)).IsApproved);
    }

    [Fact]
    public async Task Save_SecondPlanForSameWeek_IsRejected()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            context.Add(WeekPlan.Create(Week48));
            await context.SaveChangesAsync(Token);
        }

        await using var secondContext = database.CreateContext();
        secondContext.Add(WeekPlan.Create(Week48));

        await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task Save_PlansForDifferentWeeks_AreStored()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            context.Add(WeekPlan.Create(Week48));
            context.Add(WeekPlan.Create(Week48.Next));
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.Equal(2, await readContext.Set<WeekPlan>().CountAsync(Token));
    }
}
