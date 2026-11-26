using DutyRoster.Domain.Absences;

namespace DutyRoster.Application.Absences;

/// <summary>
/// An absence as shown to the user.
/// </summary>
/// <param name="Id">The id of the absence.</param>
/// <param name="EmployeeId">The id of the absent employee.</param>
/// <param name="From">The first day.</param>
/// <param name="To">The last day, inclusive.</param>
/// <param name="Kind">The kind of the absence.</param>
public sealed record AbsenceDto(Guid Id, Guid EmployeeId, DateOnly From, DateOnly To, AbsenceKind Kind);

/// <summary>
/// The absence list of one employee.
/// </summary>
/// <param name="EmployeeId">The id of the employee.</param>
/// <param name="EmployeeName">The name of the employee.</param>
/// <param name="Absences">The absences of the employee, sorted by first and last day.</param>
public sealed record EmployeeAbsencesDto(Guid EmployeeId, string EmployeeName, IReadOnlyList<AbsenceDto> Absences);
