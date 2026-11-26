using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Employees;

/// <summary>
/// The expected errors of <see cref="Employee"/>.
/// </summary>
public static class EmployeeErrors
{
    /// <summary>
    /// The name is missing or consists only of white space.
    /// </summary>
    public static readonly DomainError NameRequired = new("Employee.NameRequired");

    /// <summary>
    /// No employee with the given id exists.
    /// </summary>
    public static readonly DomainError NotFound = new("Employee.NotFound");
}
