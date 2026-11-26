using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Scheduling;

/// <summary>
/// Everything the week view shows for one ISO week (US-5, US-6, US-7).
/// </summary>
/// <param name="Week">The shown week.</param>
/// <param name="Days">The seven days from Monday to Sunday.</param>
/// <param name="ShiftRows">One row per work shift type, sorted by start time and name.</param>
/// <param name="OnCallDays">The on-call assignments of each day from Monday to Sunday (US-6).</param>
/// <param name="AbsenceDays">The absent employees of each day from Monday to Sunday (US-7 AK 5).</param>
/// <param name="Employees">The employees that can be assigned, sorted by name.</param>
public sealed record WeekScheduleDto(
    IsoWeek Week,
    IReadOnlyList<DateOnly> Days,
    IReadOnlyList<ShiftRowDto> ShiftRows,
    IReadOnlyList<OnCallDayDto> OnCallDays,
    IReadOnlyList<AbsenceDayDto> AbsenceDays,
    IReadOnlyList<EmployeeOptionDto> Employees)
{
    /// <summary>
    /// Gets the week before the shown week.
    /// </summary>
    public IsoWeek Previous => Week.Previous;

    /// <summary>
    /// Gets the week after the shown week.
    /// </summary>
    public IsoWeek Next => Week.Next;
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
public sealed record ShiftCellDto(DateOnly Date, IReadOnlyList<AssignmentDto> Assignments);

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
