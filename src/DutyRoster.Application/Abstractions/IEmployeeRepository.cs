using DutyRoster.Domain.Employees;

namespace DutyRoster.Application.Abstractions;

/// <summary>
/// Provides access to the stored employees including their qualification assignments.
/// Changes are persisted by <see cref="IUnitOfWork"/>.
/// </summary>
public interface IEmployeeRepository
{
    /// <summary>
    /// Loads all employees.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All employees in no particular order.</returns>
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads an employee by its id; changes to it are tracked.
    /// </summary>
    /// <param name="id">The id of the employee.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The employee, or <see langword="null"/> if none exists with this id.</returns>
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new employee; it is stored with the next <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="employee">The new employee.</param>
    void Add(Employee employee);
}
