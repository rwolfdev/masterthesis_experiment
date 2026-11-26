namespace DutyRoster.Domain.Rules;

/// <summary>
/// Rule 3, maximum daily working time: the working time of an employee on a calendar day exceeds
/// <see cref="RuleParameters.MaximumDailyWorkingTime"/>. The on-call duty does not count as working time (A-3).
/// </summary>
public sealed class MaximumDailyWorkingTimeRule : IScheduleRule
{
    /// <summary>
    /// Reports a violation for each employee and day on which the summed duration of the work shifts beginning on
    /// that day exceeds the maximum. A shift over midnight counts fully for the day it begins on (K-2).
    /// All work shifts of the employee on that day are marked.
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var maximum = context.Parameters.MaximumDailyWorkingTime;
        return context.WorkShifts
            .GroupBy(shift => (shift.EmployeeId, shift.Date))
            .Where(day => day.Aggregate(TimeSpan.Zero, (sum, shift) => sum + shift.Period!.Duration) > maximum)
            .Select(day => new Violation(
                RuleKind.MaximumDailyWorkingTime,
                day.Key.Date,
                [day.Key.EmployeeId],
                day.Select(shift => shift.AssignmentId)));
    }
}
