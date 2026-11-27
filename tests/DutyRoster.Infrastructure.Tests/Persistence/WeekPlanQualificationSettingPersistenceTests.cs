using DutyRoster.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Tests.Persistence;

public sealed class WeekPlanQualificationSettingPersistenceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Save_PlanWithSetting_CanBeLoadedWithSetting()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        await using (var context = database.CreateContext())
        {
            context.Add(plan);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await readContext.Set<WeekPlan>().SingleAsync(Token);

        Assert.True(loaded.AllowsQualificationShortfall);
        Assert.False(loaded.IsApproved);
    }

    [Fact]
    public async Task Save_ClearedSetting_IsStored()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var plan = WeekPlan.Create(Week48);
        plan.SetQualificationShortfallAllowed(true);
        await using (var context = database.CreateContext())
        {
            context.Add(plan);
            await context.SaveChangesAsync(Token);
        }

        await using (var context = database.CreateContext())
        {
            var tracked = await context.Set<WeekPlan>().SingleAsync(Token);
            tracked.SetQualificationShortfallAllowed(false);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.False((await readContext.Set<WeekPlan>().SingleAsync(Token)).AllowsQualificationShortfall);
    }
}
