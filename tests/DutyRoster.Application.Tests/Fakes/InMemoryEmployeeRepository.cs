using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Employees;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps employees in memory. Added entries become visible only after the unit of work saved,
/// like a database repository.
/// </summary>
internal sealed class InMemoryEmployeeRepository : IEmployeeRepository
{
    private readonly List<Employee> _stored = [];
    private readonly List<Employee> _pending = [];

    public InMemoryEmployeeRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pending);
            _pending.Clear();
        };
    }

    public IReadOnlyList<Employee> Stored => _stored;

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Employee>>(_stored.ToList());

    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(employee => employee.Id == id));

    public void Add(Employee employee) => _pending.Add(employee);

    public Employee Seed(string name, params Guid[] qualificationIds)
    {
        var employee = Employee.Create(name, qualificationIds).Value;
        _stored.Add(employee);
        return employee;
    }
}
