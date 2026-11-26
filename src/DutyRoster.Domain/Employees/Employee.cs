using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Employees;

/// <summary>
/// An employee who can be scheduled. Employees are data objects, not users, and cannot be deleted (K-10).
/// Qualifications are only shown; they are not checked when assigning shifts (K-4).
/// </summary>
public sealed class Employee
{
    private readonly List<EmployeeQualification> _qualifications = [];

    private Employee(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>
    /// Gets the identifier of the employee.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the name of the employee, without leading or trailing white space.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the assigned qualifications.
    /// </summary>
    public IReadOnlyCollection<EmployeeQualification> Qualifications => _qualifications.AsReadOnly();

    /// <summary>
    /// Gets the ids of the assigned qualifications, each at most once.
    /// </summary>
    public IReadOnlyCollection<Guid> QualificationIds =>
        _qualifications.Select(qualification => qualification.QualificationId).ToList();

    /// <summary>
    /// Creates a new employee with a new identifier.
    /// </summary>
    /// <param name="name">The name; leading and trailing white space is removed.</param>
    /// <param name="qualificationIds">The ids of the assigned qualifications; duplicates are ignored.</param>
    /// <returns>The new employee, or <see cref="EmployeeErrors.NameRequired"/> if the name is missing.</returns>
    public static Result<Employee> Create(string? name, IEnumerable<Guid> qualificationIds)
    {
        ArgumentNullException.ThrowIfNull(qualificationIds);

        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Employee>(EmployeeErrors.NameRequired);
        }

        var employee = new Employee(Guid.CreateVersion7(), name.Trim());
        employee.SetQualifications(qualificationIds);
        return Result.Success(employee);
    }

    /// <summary>
    /// Changes the name of the employee.
    /// </summary>
    /// <param name="name">The new name; leading and trailing white space is removed.</param>
    /// <returns>Success, or <see cref="EmployeeErrors.NameRequired"/> if the name is missing; then the name is unchanged.</returns>
    public Result Rename(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(EmployeeErrors.NameRequired);
        }

        Name = name.Trim();
        return Result.Success();
    }

    /// <summary>
    /// Replaces the assigned qualifications.
    /// </summary>
    /// <param name="qualificationIds">The ids of the qualifications to assign; duplicates are ignored.</param>
    public void SetQualifications(IEnumerable<Guid> qualificationIds)
    {
        ArgumentNullException.ThrowIfNull(qualificationIds);

        var requestedIds = qualificationIds.Distinct().ToList();

        // Unchanged assignments are kept as they are, so persistence only sees the actual difference.
        _qualifications.RemoveAll(qualification => !requestedIds.Contains(qualification.QualificationId));
        var newIds = requestedIds.Where(id => _qualifications.TrueForAll(existing => existing.QualificationId != id));
        _qualifications.AddRange(newIds.Select(id => new EmployeeQualification(id)).ToList());
    }
}
