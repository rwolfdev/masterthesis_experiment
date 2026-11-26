using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class ShiftTypeRepositoryTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);
    private static readonly TimeOnly TwentyTwo = new(22, 30);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetByIdAsync_FreshDatabase_ReturnsSeededOnCallDuty()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();

        var onCall = await CreateRepository(context).GetByIdAsync(ShiftType.OnCallId, Token);

        Assert.NotNull(onCall);
        Assert.Equal("Rufdienst", onCall.Name);
        Assert.True(onCall.IsOnCall);
        Assert.Null(onCall.Start);
        Assert.Null(onCall.End);
        Assert.Null(onCall.RequiredStaff);
    }

    [Fact]
    public async Task GetAllAsync_FreshDatabase_ContainsOnlyOnCallDuty()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();

        var all = await CreateRepository(context).GetAllAsync(Token);

        Assert.Equal(ShiftType.OnCallId, Assert.Single(all).Id);
    }

    [Fact]
    public async Task Add_SavedWorkShift_CanBeLoadedWithAllValues()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var shiftType = ShiftType.CreateWork("Nachtdienst", TwentyTwo, Six, 2).Value;
        await AddAsync(database, shiftType);

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(shiftType.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal("Nachtdienst", loaded.Name);
        Assert.Equal(ShiftKind.Work, loaded.Kind);
        Assert.Equal(TwentyTwo, loaded.Start);
        Assert.Equal(Six, loaded.End);
        Assert.Equal(2, loaded.RequiredStaff);
        Assert.True(loaded.CrossesMidnight);
    }

    [Fact]
    public async Task GetByIdAsync_UpdatedAndSaved_PersistsNewValues()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3).Value;
        await AddAsync(database, shiftType);

        await using (var context = database.CreateContext())
        {
            var tracked = await CreateRepository(context).GetByIdAsync(shiftType.Id, Token);
            tracked!.Update("Spätdienst", Fourteen, TwentyTwo, 1);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(shiftType.Id, Token);
        Assert.Equal("Spätdienst", loaded!.Name);
        Assert.Equal(Fourteen, loaded.Start);
        Assert.Equal(TwentyTwo, loaded.End);
        Assert.Equal(1, loaded.RequiredStaff);
    }

    [Fact]
    public async Task SaveChangesAsync_NameDiffersOnlyInCase_IsRejectedByUniqueIndex()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();
        CreateRepository(context).Add(ShiftType.CreateWork("RUFDIENST", Six, Fourteen, 1).Value);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task SaveChangesAsync_WorkShift_StoresKindAsText()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 1).Value;
        await AddAsync(database, shiftType);

        await using var context = database.CreateContext();
        var kinds = await context.Database
            .SqlQuery<string>($"SELECT Kind AS Value FROM ShiftTypes ORDER BY Kind")
            .ToListAsync(Token);

        Assert.Equal(["OnCall", "Work"], kinds);
    }

    [Fact]
    public void AddInfrastructure_Scope_ResolvesShiftTypeRepository()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<ShiftTypeRepository>(scope.ServiceProvider.GetRequiredService<IShiftTypeRepository>());
    }

    private static ShiftTypeRepository CreateRepository(DutyRosterDbContext context) => new(context);

    private static async Task AddAsync(InMemoryDatabase database, ShiftType shiftType)
    {
        await using var context = database.CreateContext();
        CreateRepository(context).Add(shiftType);
        await context.SaveChangesAsync(Token);
    }
}
