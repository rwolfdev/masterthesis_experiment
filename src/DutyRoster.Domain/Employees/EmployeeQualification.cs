namespace DutyRoster.Domain.Employees;

/// <summary>
/// The assignment of a catalog qualification to an employee, referring to the qualification by id.
/// </summary>
/// <param name="QualificationId">The id of the assigned qualification.</param>
public sealed record EmployeeQualification(Guid QualificationId);
