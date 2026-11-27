using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Scheduling;

/// <summary>
/// The use case "determine the check result of a week" with its violations, understaffing and missing
/// qualifications (US-8, US-14, US-17). The result is computed on every call and never stored, so it always
/// reflects the current assignments, shift types, absences and qualifications of the employees (US-8 AK 1).
/// </summary>
/// <param name="assignments">The assignment repository.</param>
/// <param name="employees">The employee repository, whose current qualifications count for the requirements (R-16).</param>
/// <param name="shiftTypes">The shift type repository.</param>
/// <param name="absences">The absence repository.</param>
/// <param name="checker">The rule check.</param>
public sealed class WeekCheckService(
    IAssignmentRepository assignments,
    IEmployeeRepository employees,
    IShiftTypeRepository shiftTypes,
    IAbsenceRepository absences,
    ScheduleChecker checker)
{
    /// <summary>
    /// Checks a week against all rules, including the assignments of the previous and the next week (K-6, A-4),
    /// and determines its understaffing and missing qualifications.
    /// </summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The check result of the week with violations, understaffing and missing qualifications.</returns>
    public async Task<CheckResult> CheckWeekAsync(IsoWeek week, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(week);

        var firstDay = week.Previous.Monday;
        var lastDay = week.Next.Sunday;
        var rangeAssignments = await assignments.GetByDateRangeAsync(firstDay, lastDay, cancellationToken).ConfigureAwait(false);
        var allShiftTypes = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var rangeAbsences = await absences.GetOverlappingAsync(firstDay, lastDay, cancellationToken).ConfigureAwait(false);
        var allEmployees = await employees.GetAllAsync(cancellationToken).ConfigureAwait(false);

        var shiftTypesById = allShiftTypes.ToDictionary(shiftType => shiftType.Id);
        var shifts = rangeAssignments
            .Select(assignment => ScheduledShift.From(assignment, shiftTypesById[assignment.ShiftTypeId]))
            .ToList();

        var violations = checker.Check(week, shifts, rangeAbsences).Violations;
        var shortfalls = StaffingAnalyzer.Analyze(week, allShiftTypes, shifts);
        var qualificationShortfalls = QualificationAnalyzer.Analyze(week, allShiftTypes, shifts, allEmployees);
        return new CheckResult(violations, shortfalls, qualificationShortfalls);
    }
}
