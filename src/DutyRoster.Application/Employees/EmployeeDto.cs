using DutyRoster.Application.Qualifications;

namespace DutyRoster.Application.Employees;

/// <summary>
/// An employee as shown to the user.
/// </summary>
/// <param name="Id">The id of the employee.</param>
/// <param name="Name">The name of the employee.</param>
/// <param name="Qualifications">The assigned qualifications with their current names, sorted by name.</param>
public sealed record EmployeeDto(Guid Id, string Name, IReadOnlyList<QualificationDto> Qualifications);
