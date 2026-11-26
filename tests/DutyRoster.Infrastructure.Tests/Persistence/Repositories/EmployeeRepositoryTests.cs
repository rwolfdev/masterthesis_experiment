using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class EmployeeRepositoryTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_SavedEmployeeWithQualifications_CanBeLoadedById()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var (firstAid, forklift) = await SeedQualificationsAsync(database);
        var employee = Employee.Create("Anna Berger", [firstAid, forklift]).Value;
        await AddAsync(database, employee);

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(employee.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal("Anna Berger", loaded.Name);
        Assert.Equivalent(new[] { firstAid, forklift }, loaded.QualificationIds, strict: true);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownId_ReturnsNull()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();

        Assert.Null(await CreateRepository(context).GetByIdAsync(Guid.NewGuid(), Token));
    }

    [Fact]
    public async Task GetAllAsync_SavedEmployees_ReturnsAllWithQualifications()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var (firstAid, _) = await SeedQualificationsAsync(database);
        await AddAsync(database, Employee.Create("Anna Berger", [firstAid]).Value);
        await AddAsync(database, Employee.Create("Paul Otto", []).Value);

        await using var readContext = database.CreateContext();
        var all = await CreateRepository(readContext).GetAllAsync(Token);

        Assert.Equal(["Anna Berger", "Paul Otto"], all.Select(employee => employee.Name).Order());
        Assert.Equal([firstAid], all.Single(employee => employee.Name == "Anna Berger").QualificationIds);
    }

    [Fact]
    public async Task GetByIdAsync_ChangedAndSaved_PersistsNameAndQualifications()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var (firstAid, forklift) = await SeedQualificationsAsync(database);
        var employee = Employee.Create("Anna Berger", [firstAid]).Value;
        await AddAsync(database, employee);

        await using (var context = database.CreateContext())
        {
            var tracked = await CreateRepository(context).GetByIdAsync(employee.Id, Token);
            tracked!.Rename("Anna Schulz");
            tracked.SetQualifications([forklift]);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(employee.Id, Token);
        Assert.Equal("Anna Schulz", loaded!.Name);
        Assert.Equal([forklift], loaded.QualificationIds);
    }

    [Fact]
    public async Task GetByIdAsync_SameQualificationsSetAgain_KeepsQualifications()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var (firstAid, forklift) = await SeedQualificationsAsync(database);
        var employee = Employee.Create("Anna Berger", [firstAid]).Value;
        await AddAsync(database, employee);

        await using (var context = database.CreateContext())
        {
            var tracked = await CreateRepository(context).GetByIdAsync(employee.Id, Token);
            tracked!.SetQualifications([firstAid, forklift]);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(employee.Id, Token);
        Assert.Equivalent(new[] { firstAid, forklift }, loaded!.QualificationIds, strict: true);
    }

    [Fact]
    public async Task SaveChangesAsync_UnknownQualification_IsRejectedByForeignKey()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();
        CreateRepository(context).Add(Employee.Create("Anna Berger", [Guid.NewGuid()]).Value);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    [Fact]
    public void AddInfrastructure_Scope_ResolvesEmployeeRepository()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<EmployeeRepository>(scope.ServiceProvider.GetRequiredService<IEmployeeRepository>());
    }

    private static EmployeeRepository CreateRepository(DutyRosterDbContext context) => new(context);

    private static async Task AddAsync(InMemoryDatabase database, Employee employee)
    {
        await using var context = database.CreateContext();
        CreateRepository(context).Add(employee);
        await context.SaveChangesAsync(Token);
    }

    private static async Task<(Guid FirstAid, Guid Forklift)> SeedQualificationsAsync(InMemoryDatabase database)
    {
        var firstAid = Qualification.Create("Erste Hilfe").Value;
        var forklift = Qualification.Create("Staplerschein").Value;
        await using var context = database.CreateContext();
        var repository = new QualificationRepository(context);
        repository.Add(firstAid);
        repository.Add(forklift);
        await context.SaveChangesAsync(Token);
        return (firstAid.Id, forklift.Id);
    }
}
