namespace DutyRoster.Domain.Rules;

/// <summary>
/// Rule 5, on-call gap: on a day of the checked week nobody or more than one employee is assigned to the on-call
/// duty (product spec 3.5). An on-call gap is reported only as this violation, not as understaffing (K-7).
/// </summary>
public sealed class OnCallCoverageRule : IScheduleRule
{
    /// <summary>
    /// Reports a violation for each day of the checked week without exactly one on-call assignment. Without any
    /// assignment the violation names no employee (A-8); with two or more assignments it names the assigned
    /// employees and marks their assignments (US-12 AK 2), also if the same employee is assigned twice (A-10).
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Week.Days
            .Select(day => (Day: day, OnCall: context.Shifts.Where(shift => !shift.IsWork && shift.Date == day).ToList()))
            .Where(entry => entry.OnCall.Count != 1)
            .Select(entry => new Violation(
                RuleKind.OnCallCoverage,
                entry.Day,
                entry.OnCall.Select(shift => shift.EmployeeId),
                entry.OnCall.Select(shift => shift.AssignmentId)));
    }
}
