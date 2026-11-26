using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class QualificationRepositoryTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_SavedQualification_CanBeLoadedById()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var qualification = Qualification.Create("Erste Hilfe").Value;
        await using (var context = database.CreateContext())
        {
            CreateRepository(context).Add(qualification);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(qualification.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(qualification.Id, loaded.Id);
        Assert.Equal("Erste Hilfe", loaded.Name);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();

        Assert.Null(await CreateRepository(context).GetByIdAsync(Guid.NewGuid(), Token));
    }

    [Fact]
    public async Task GetAllAsync_SavedQualifications_ReturnsAll()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            var repository = CreateRepository(context);
            repository.Add(Qualification.Create("Erste Hilfe").Value);
            repository.Add(Qualification.Create("Staplerschein").Value);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var all = await CreateRepository(readContext).GetAllAsync(Token);

        Assert.Equal(["Erste Hilfe", "Staplerschein"], all.Select(qualification => qualification.Name).Order());
    }

    [Fact]
    public async Task GetByIdAsync_RenamedAndSaved_PersistsNewName()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var qualification = Qualification.Create("Erste Hilfe").Value;
        await using (var context = database.CreateContext())
        {
            CreateRepository(context).Add(qualification);
            await context.SaveChangesAsync(Token);
        }

        await using (var context = database.CreateContext())
        {
            var tracked = await CreateRepository(context).GetByIdAsync(qualification.Id, Token);
            tracked!.Rename("Ersthelfer");
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.Equal("Ersthelfer", (await CreateRepository(readContext).GetByIdAsync(qualification.Id, Token))!.Name);
    }

    [Fact]
    public async Task SaveChangesAsync_NameDiffersOnlyInCase_IsRejectedByUniqueIndex()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using (var context = database.CreateContext())
        {
            CreateRepository(context).Add(Qualification.Create("Erste Hilfe").Value);
            await context.SaveChangesAsync(Token);
        }

        await using var secondContext = database.CreateContext();
        CreateRepository(secondContext).Add(Qualification.Create("ERSTE HILFE").Value);

        await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync(Token));
    }

    [Fact]
    public void AddInfrastructure_Scope_ResolvesRepositoryAndUnitOfWorkOnSharedContext()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        var repository = scope.ServiceProvider.GetRequiredService<IQualificationRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        Assert.NotNull(repository);
        Assert.Same(scope.ServiceProvider.GetRequiredService<DutyRosterDbContext>(), unitOfWork);
    }

    private static QualificationRepository CreateRepository(DutyRosterDbContext context) => new(context);
}
