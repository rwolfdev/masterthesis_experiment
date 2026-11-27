using DutyRoster.Application.Scheduling;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Web.Pages.Schedule;

/// <summary>
/// The input of the partials that render the content of one cell of the week view: the assignments with their
/// remove buttons and violation marks, and the form to add an assignment.
/// </summary>
/// <param name="Week">The shown week, used to return to it after an action.</param>
/// <param name="Date">The day of the cell.</param>
/// <param name="ShiftTypeId">The work shift type of the cell, or <see langword="null"/> for the on-call duty.</param>
/// <param name="Assignments">The assignments of the cell.</param>
/// <param name="Employees">The employees that can be selected.</param>
/// <param name="Violations">The violations of the shown week (US-8).</param>
/// <param name="Shortfall">The understaffing of a work shift cell, or <see langword="null"/> (US-14).</param>
/// <param name="QualificationShortfalls">
/// The missing qualifications of a work shift cell, or <see langword="null"/> for none (US-17).
/// </param>
public sealed record CellModel(
    IsoWeek Week,
    DateOnly Date,
    Guid? ShiftTypeId,
    IReadOnlyList<AssignmentDto> Assignments,
    IReadOnlyList<EmployeeOptionDto> Employees,
    IReadOnlyList<ViolationDto> Violations,
    ShortfallDto? Shortfall = null,
    IReadOnlyList<QualificationShortfallDto>? QualificationShortfalls = null)
{
    /// <summary>
    /// Gets the missing qualifications of the cell; empty for none or for the on-call duty (CR-5).
    /// </summary>
    public IReadOnlyList<QualificationShortfallDto> MissingQualifications => QualificationShortfalls ?? [];

    /// <summary>
    /// Gets a value indicating whether the cell shows a warning: understaffing or a missing qualification (CR-6).
    /// </summary>
    public bool HasWarning => Shortfall is not null || MissingQualifications.Count > 0;

    /// <summary>
    /// Gets the page handler that adds an assignment to this cell.
    /// </summary>
    public string AssignHandler => ShiftTypeId is null ? "AssignOnCall" : "Assign";

    /// <summary>
    /// Gets an id that is unique within the page, used to connect label and selection.
    /// </summary>
    public string FieldId => $"employee-{ShiftTypeId?.ToString() ?? "oncall"}-{Date:yyyy-MM-dd}";

    /// <summary>
    /// Gets the on-call violations of this day that involve no assignment, such as a day without on-call duty
    /// (A-8); they are marked on the on-call cell itself. Empty for a work shift cell.
    /// </summary>
    public IReadOnlyList<RuleKind> CellRules =>
        ShiftTypeId is not null
            ? []
            : Violations
                .Where(violation => violation.Rule == RuleKind.OnCallCoverage
                    && violation.Date == Date
                    && violation.AssignmentIds.Count == 0)
                .Select(violation => violation.Rule)
                .Distinct()
                .ToList();

    /// <summary>
    /// Gets a value indicating whether the cell shows at least one violation mark.
    /// </summary>
    public bool HasViolation => CellRules.Count > 0 || Assignments.Any(assignment => RulesOf(assignment.Id).Count > 0);

    /// <summary>
    /// Gets the distinct rules an assignment of this cell violates, in rule order.
    /// </summary>
    /// <param name="assignmentId">The id of the assignment.</param>
    /// <returns>The violated rules; empty if the assignment is not involved in a violation.</returns>
    public IReadOnlyList<RuleKind> RulesOf(Guid assignmentId) =>
        Violations
            .Where(violation => violation.AssignmentIds.Contains(assignmentId))
            .Select(violation => violation.Rule)
            .Distinct()
            .Order()
            .ToList();
}
