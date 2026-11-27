using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Scheduling;

/// <summary>
/// Everything the week view shows for one ISO week (US-5 to US-8, US-14, US-15).
/// </summary>
/// <param name="Week">The shown week.</param>
/// <param name="Days">The seven days from Monday to Sunday.</param>
/// <param name="ShiftRows">One row per work shift type, sorted by start time and name.</param>
/// <param name="OnCallDays">The on-call assignments of each day from Monday to Sunday (US-6).</param>
/// <param name="AbsenceDays">The absent employees of each day from Monday to Sunday (US-7 AK 5).</param>
/// <param name="Employees">The employees that can be assigned, sorted by name.</param>
/// <param name="Violations">The rule violations related to the week, sorted by day and rule (US-8).</param>
/// <param name="IsApproved">Whether the plan of the week is approved (US-15).</param>
/// <param name="AllowsQualificationShortfall">Whether the week allows missing qualifications (US-18, CR-7).</param>
public sealed record WeekScheduleDto(
    IsoWeek Week,
    IReadOnlyList<DateOnly> Days,
    IReadOnlyList<ShiftRowDto> ShiftRows,
    IReadOnlyList<OnCallDayDto> OnCallDays,
    IReadOnlyList<AbsenceDayDto> AbsenceDays,
    IReadOnlyList<EmployeeOptionDto> Employees,
    IReadOnlyList<ViolationDto> Violations,
    bool IsApproved,
    bool AllowsQualificationShortfall)
{
    /// <summary>
    /// Gets the week before the shown week.
    /// </summary>
    public IsoWeek Previous => Week.Previous;

    /// <summary>
    /// Gets the week after the shown week.
    /// </summary>
    public IsoWeek Next => Week.Next;

    /// <summary>
    /// Gets a value indicating whether the week has at least one rule violation.
    /// </summary>
    public bool HasViolations => Violations.Count > 0;

    /// <summary>
    /// Gets a value indicating whether at least one qualification is missing in the week (US-17).
    /// </summary>
    public bool HasQualificationShortfalls =>
        ShiftRows.Any(row => row.Cells.Any(cell => cell.QualificationShortfalls.Count > 0));

    /// <summary>
    /// Gets a value indicating whether missing qualifications prevent the approval, because the week does not
    /// allow them (US-18 AK 1).
    /// </summary>
    public bool HasBlockingQualificationShortfalls => HasQualificationShortfalls && !AllowsQualificationShortfall;

    /// <summary>
    /// Gets the names of all qualifications missing somewhere in the week, each once and sorted by name, so that the
    /// reason for a blocked approval can name them (US-18 AK 1).
    /// </summary>
    public IReadOnlyList<string> MissingQualificationNames =>
        ShiftRows
            .SelectMany(row => row.Cells)
            .SelectMany(cell => cell.QualificationShortfalls)
            .Select(shortfall => shortfall.QualificationName)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.InvariantCultureIgnoreCase)
            .ToList();

    /// <summary>
    /// Gets a value indicating whether the plan can be approved with its current check result (US-15, US-18).
    /// The approval use case decides again when it is called.
    /// </summary>
    public bool CanApprove => !HasViolations && !HasBlockingQualificationShortfalls;

    /// <summary>
    /// Determines whether an assignment is involved in at least one violation and has to be marked.
    /// </summary>
    /// <param name="assignmentId">The id of the assignment.</param>
    /// <returns><see langword="true"/> if the assignment is involved in a violation; otherwise <see langword="false"/>.</returns>
    public bool IsInViolation(Guid assignmentId) =>
        Violations.Any(violation => violation.AssignmentIds.Contains(assignmentId));
}

/// <summary>
/// A row of the week view for one work shift type.
/// </summary>
/// <param name="ShiftTypeId">The id of the shift type.</param>
/// <param name="Name">The name of the shift type.</param>
/// <param name="Start">The start time.</param>
/// <param name="End">The end time.</param>
/// <param name="CrossesMidnight">Whether the shift ends on the next day; it is still shown on the day it begins (K-2).</param>
/// <param name="RequiredStaff">The number of persons needed per day.</param>
/// <param name="Cells">One cell per day from Monday to Sunday.</param>
public sealed record ShiftRowDto(
    Guid ShiftTypeId,
    string Name,
    TimeOnly Start,
    TimeOnly End,
    bool CrossesMidnight,
    int RequiredStaff,
    IReadOnlyList<ShiftCellDto> Cells);

/// <summary>
/// A cell of the week view: one shift type on one day.
/// </summary>
/// <param name="Date">The day the shifts begin on.</param>
/// <param name="Assignments">The assignments of the cell, sorted by employee name.</param>
/// <param name="Shortfall">The understaffing of the cell, or <see langword="null"/> if enough persons are assigned (US-14, K-11).</param>
/// <param name="QualificationShortfalls">The missing qualifications of the cell, sorted by qualification name; empty if all requirements are met (US-17, CR-6).</param>
public sealed record ShiftCellDto(
    DateOnly Date,
    IReadOnlyList<AssignmentDto> Assignments,
    ShortfallDto? Shortfall,
    IReadOnlyList<QualificationShortfallDto> QualificationShortfalls);

/// <summary>
/// A missing qualification of a cell: fewer qualified persons are assigned than required (US-17). It is shown as a
/// warning like the understaffing, not as a violation (CR-6).
/// </summary>
/// <param name="QualificationId">The id of the qualification.</param>
/// <param name="QualificationName">The name of the qualification.</param>
/// <param name="Actual">The number of distinct assigned persons with the qualification.</param>
/// <param name="Required">The minimum number of qualified persons.</param>
public sealed record QualificationShortfallDto(Guid QualificationId, string QualificationName, int Actual, int Required);

/// <summary>
/// Understaffing of a cell: fewer persons are assigned than required. It is not a violation (US-14 AK 4).
/// </summary>
/// <param name="Actual">The number of distinct persons assigned.</param>
/// <param name="Required">The number of persons required.</param>
public sealed record ShortfallDto(int Actual, int Required);

/// <summary>
/// The on-call duty of one day. Zero or several assignments are possible; the rule check reports them (A-10).
/// </summary>
/// <param name="Date">The day.</param>
/// <param name="Assignments">The on-call assignments of the day, sorted by employee name.</param>
public sealed record OnCallDayDto(DateOnly Date, IReadOnlyList<AssignmentDto> Assignments);

/// <summary>
/// The absent employees of one day.
/// </summary>
/// <param name="Date">The day.</param>
/// <param name="Employees">The employees absent on that day, sorted by name.</param>
public sealed record AbsenceDayDto(DateOnly Date, IReadOnlyList<AbsentEmployeeDto> Employees);

/// <summary>
/// An employee who is absent on a day.
/// </summary>
/// <param name="EmployeeId">The id of the employee.</param>
/// <param name="EmployeeName">The name of the employee.</param>
/// <param name="Kind">The kind of the absence.</param>
public sealed record AbsentEmployeeDto(Guid EmployeeId, string EmployeeName, AbsenceKind Kind);

/// <summary>
/// An assignment as shown in the week view.
/// </summary>
/// <param name="Id">The id of the assignment.</param>
/// <param name="EmployeeId">The id of the assigned employee.</param>
/// <param name="EmployeeName">The name of the assigned employee.</param>
public sealed record AssignmentDto(Guid Id, Guid EmployeeId, string EmployeeName);

/// <summary>
/// An employee that can be selected for an assignment.
/// </summary>
/// <param name="Id">The id of the employee.</param>
/// <param name="Name">The name of the employee.</param>
public sealed record EmployeeOptionDto(Guid Id, string Name);

/// <summary>
/// A rule violation as shown in the week view: the rule, the day and the affected employees (US-8 AK 2).
/// </summary>
/// <param name="Rule">The violated rule.</param>
/// <param name="Date">The day of the violation.</param>
/// <param name="EmployeeNames">The names of the affected employees, sorted; empty for an on-call gap without anybody assigned (A-8).</param>
/// <param name="AssignmentIds">The ids of the involved assignments, which are marked in the plan.</param>
public sealed record ViolationDto(
    RuleKind Rule,
    DateOnly Date,
    IReadOnlyList<string> EmployeeNames,
    IReadOnlyList<Guid> AssignmentIds);
