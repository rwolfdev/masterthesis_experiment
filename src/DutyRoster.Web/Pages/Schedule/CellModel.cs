using DutyRoster.Application.Scheduling;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Web.Pages.Schedule;

/// <summary>
/// The input of the partials that render the content of one cell of the week view: the assignments with their
/// remove buttons and the form to add an assignment.
/// </summary>
/// <param name="Week">The shown week, used to return to it after an action.</param>
/// <param name="Date">The day of the cell.</param>
/// <param name="ShiftTypeId">The work shift type of the cell, or <see langword="null"/> for the on-call duty.</param>
/// <param name="Assignments">The assignments of the cell.</param>
/// <param name="Employees">The employees that can be selected.</param>
public sealed record CellModel(
    IsoWeek Week,
    DateOnly Date,
    Guid? ShiftTypeId,
    IReadOnlyList<AssignmentDto> Assignments,
    IReadOnlyList<EmployeeOptionDto> Employees)
{
    /// <summary>
    /// Gets the page handler that adds an assignment to this cell.
    /// </summary>
    public string AssignHandler => ShiftTypeId is null ? "AssignOnCall" : "Assign";

    /// <summary>
    /// Gets an id that is unique within the page, used to connect label and selection.
    /// </summary>
    public string FieldId => $"employee-{ShiftTypeId?.ToString() ?? "oncall"}-{Date:yyyy-MM-dd}";
}
