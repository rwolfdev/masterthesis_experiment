namespace DutyRoster.Domain.Rules;

/// <summary>
/// Rule 4, assignment during absence: an employee is assigned on a day covered by one of their absences
/// (product spec 3.6). It applies to work shifts and to the on-call duty (K-8).
/// </summary>
public sealed class AbsenceRule : IScheduleRule
{
    /// <summary>
    /// Reports one violation for each assignment whose day is covered by an absence of the assigned employee.
    /// The first and the last day of an absence are included (US-13 AK 5); for a shift over midnight the day it
    /// begins on counts (A-1).
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Shifts
            .Where(shift => context.Absences.Any(absence => absence.EmployeeId == shift.EmployeeId && absence.Covers(shift.Date)))
            .Select(shift => new Violation(
                RuleKind.AssignmentDuringAbsence,
                shift.Date,
                [shift.EmployeeId],
                [shift.AssignmentId]));
    }
}
