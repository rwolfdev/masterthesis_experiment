using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Employees;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class AbsenceRepositoryTests
{
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_SavedAbsence_CanBeLoadedWithAllValues()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var absence = Absence.Create(employeeId, Monday, Sunday, AbsenceKind.Sickness).Value;
        await AddAsync(database, absence);

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(absence.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(employeeId, loaded.EmployeeId);
        Assert.Equal(Monday, loaded.From);
        Assert.Equal(Sunday, loaded.To);
        Assert.Equal(AbsenceKind.Sickness, loaded.Kind);
    }

    [Fact]
    public async Task GetByEmployeeAsync_AbsencesOfTwoEmployees_ReturnsOnlyThoseOfEmployee()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var anna = await SeedEmployeeAsync(database);
        var paul = await SeedEmployeeAsync(database);
        await AddAsync(database, Absence.Create(anna, Monday, Monday, AbsenceKind.Vacation).Value);
        await AddAsync(database, Absence.Create(paul, Monday, Monday, AbsenceKind.Vacation).Value);

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByEmployeeAsync(anna, Token);

        Assert.Equal(anna, Assert.Single(loaded).EmployeeId);
    }

    [Fact]
    public async Task GetOverlappingAsync_AbsencesAroundWeek_ReturnsThoseSharingADay()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var before = Absence.Create(employeeId, Monday.AddDays(-7), Monday.AddDays(-1), AbsenceKind.Vacation).Value;
        var touchingMonday = Absence.Create(employeeId, Monday.AddDays(-3), Monday, AbsenceKind.Vacation).Value;
        var spanning = Absence.Create(employeeId, Monday.AddDays(-10), Sunday.AddDays(10), AbsenceKind.Sickness).Value;
        var touchingSunday = Absence.Create(employeeId, Sunday, Sunday.AddDays(3), AbsenceKind.Other).Value;
        var after = Absence.Create(employeeId, Sunday.AddDays(1), Sunday.AddDays(5), AbsenceKind.Other).Value;
        foreach (var absence in new[] { before, touchingMonday, spanning, touchingSunday, after })
        {
            await AddAsync(database, absence);
        }

        await using var readContext = database.CreateContext();
        var overlapping = await CreateRepository(readContext).GetOverlappingAsync(Monday, Sunday, Token);

        Assert.Equivalent(
            new[] { touchingMonday.Id, spanning.Id, touchingSunday.Id },
            overlapping.Select(absence => absence.Id),
            strict: true);
    }

    [Fact]
    public async Task GetByIdAsync_UpdatedAndSaved_PersistsNewValues()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var absence = Absence.Create(employeeId, Monday, Sunday, AbsenceKind.Vacation).Value;
        await AddAsync(database, absence);

        await using (var context = database.CreateContext())
        {
            var tracked = await CreateRepository(context).GetByIdAsync(absence.Id, Token);
            tracked!.Update(Monday.AddDays(1), Monday.AddDays(2), AbsenceKind.Other);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(absence.Id, Token);
        Assert.Equal(Monday.AddDays(1), loaded!.From);
        Assert.Equal(Monday.AddDays(2), loaded.To);
        Assert.Equal(AbsenceKind.Other, loaded.Kind);
    }

    [Fact]
    public async Task Remove_SavedAbsence_IsDeleted()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var absence = Absence.Create(employeeId, Monday, Sunday, AbsenceKind.Vacation).Value;
        await AddAsync(database, absence);

        await using (var context = database.CreateContext())
        {
            var repository = CreateRepository(context);
            repository.Remove((await repository.GetByIdAsync(absence.Id, Token))!);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.Null(await CreateRepository(readContext).GetByIdAsync(absence.Id, Token));
    }

    [Fact]
    public async Task SaveChangesAsync_Absence_StoresKindAsText()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        await AddAsync(database, Absence.Create(employeeId, Monday, Sunday, AbsenceKind.Sickness).Value);

        await using var context = database.CreateContext();
        var kinds = await context.Database.SqlQuery<string>($"SELECT Kind AS Value FROM Absences").ToListAsync(Token);

        Assert.Equal(["Sickness"], kinds);
    }

    [Fact]
    public async Task SaveChangesAsync_UnknownEmployee_IsRejectedByForeignKey()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();
        CreateRepository(context).Add(Absence.Create(Guid.NewGuid(), Monday, Sunday, AbsenceKind.Vacation).Value);

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    [Fact]
    public void AddInfrastructure_Scope_ResolvesAbsenceRepository()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<AbsenceRepository>(scope.ServiceProvider.GetRequiredService<IAbsenceRepository>());
    }

    private static AbsenceRepository CreateRepository(DutyRosterDbContext context) => new(context);

    private static async Task AddAsync(InMemoryDatabase database, Absence absence)
    {
        await using var context = database.CreateContext();
        CreateRepository(context).Add(absence);
        await context.SaveChangesAsync(Token);
    }

    private static async Task<Guid> SeedEmployeeAsync(InMemoryDatabase database)
    {
        var employee = Employee.Create("Anna Berger", []).Value;
        await using var context = database.CreateContext();
        new EmployeeRepository(context).Add(employee);
        await context.SaveChangesAsync(Token);
        return employee.Id;
    }
}
