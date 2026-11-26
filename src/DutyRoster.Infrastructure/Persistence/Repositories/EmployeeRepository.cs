using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IEmployeeRepository"/>. The qualification assignments are owned
/// by the employee and therefore always loaded with it.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class EmployeeRepository(DutyRosterDbContext dbContext) : IEmployeeRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<Employee>().ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Employee>().SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    /// <inheritdoc />
    public void Add(Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);
        dbContext.Set<Employee>().Add(employee);
    }
}
