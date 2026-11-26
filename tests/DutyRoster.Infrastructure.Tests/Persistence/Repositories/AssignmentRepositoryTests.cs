using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Infrastructure.Persistence;
using DutyRoster.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DutyRoster.Infrastructure.Tests.Persistence.Repositories;

public sealed class AssignmentRepositoryTests
{
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_SavedAssignment_CanBeLoadedById()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var assignment = Assignment.Create(employeeId, ShiftType.OnCallId, Monday);
        await AddAsync(database, assignment);

        await using var readContext = database.CreateContext();
        var loaded = await CreateRepository(readContext).GetByIdAsync(assignment.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal(employeeId, loaded.EmployeeId);
        Assert.Equal(ShiftType.OnCallId, loaded.ShiftTypeId);
        Assert.Equal(Monday, loaded.Date);
    }

    [Fact]
    public async Task GetByDateRangeAsync_AssignmentsInAndAroundWeek_ReturnsOnlyThoseInRangeIncludingBounds()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        foreach (var date in new[] { Monday.AddDays(-1), Monday, Sunday, Sunday.AddDays(1) })
        {
            await AddAsync(database, Assignment.Create(employeeId, ShiftType.OnCallId, date));
        }

        await using var readContext = database.CreateContext();
        var inWeek = await CreateRepository(readContext).GetByDateRangeAsync(Monday, Sunday, Token);

        Assert.Equal([Monday, Sunday], inWeek.Select(assignment => assignment.Date).Order());
    }

    [Fact]
    public async Task Remove_SavedAssignment_IsDeleted()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        var assignment = Assignment.Create(employeeId, ShiftType.OnCallId, Monday);
        await AddAsync(database, assignment);

        await using (var context = database.CreateContext())
        {
            var repository = CreateRepository(context);
            repository.Remove((await repository.GetByIdAsync(assignment.Id, Token))!);
            await context.SaveChangesAsync(Token);
        }

        await using var readContext = database.CreateContext();
        Assert.Null(await CreateRepository(readContext).GetByIdAsync(assignment.Id, Token));
    }

    [Fact]
    public async Task SaveChangesAsync_UnknownEmployee_IsRejectedByForeignKey()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        await using var context = database.CreateContext();
        CreateRepository(context).Add(Assignment.Create(Guid.NewGuid(), ShiftType.OnCallId, Monday));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task SaveChangesAsync_UnknownShiftType_IsRejectedByForeignKey()
    {
        await using var database = await InMemoryDatabase.CreateAsync(Token);
        var employeeId = await SeedEmployeeAsync(database);
        await using var context = database.CreateContext();
        CreateRepository(context).Add(Assignment.Create(employeeId, Guid.NewGuid(), Monday));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));
    }

    [Fact]
    public void AddInfrastructure_Scope_ResolvesAssignmentRepository()
    {
        using var provider = new ServiceCollection()
            .AddInfrastructure("Data Source=:memory:")
            .BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<AssignmentRepository>(scope.ServiceProvider.GetRequiredService<IAssignmentRepository>());
    }

    private static AssignmentRepository CreateRepository(DutyRosterDbContext context) => new(context);

    private static async Task AddAsync(InMemoryDatabase database, Assignment assignment)
    {
        await using var context = database.CreateContext();
        CreateRepository(context).Add(assignment);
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
