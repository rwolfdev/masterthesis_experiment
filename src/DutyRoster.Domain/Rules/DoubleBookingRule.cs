namespace DutyRoster.Domain.Rules;

/// <summary>
/// Rule 1, double booking: an employee is assigned to two work shifts whose periods overlap (K-3).
/// Shifts that only touch, such as 06:00–10:00 and 10:00–14:00, do not overlap (US-9 AK 2).
/// The on-call duty is not considered (A-3).
/// </summary>
public sealed class DoubleBookingRule : IScheduleRule
{
    /// <summary>
    /// Reports one violation for each pair of overlapping work shifts of the same employee, including shifts over
    /// midnight and across week boundaries (US-9 AK 3). The day of a violation is the day the later shift begins
    /// on; both assignments are marked (AN-5).
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.WorkShifts
            .GroupBy(shift => shift.EmployeeId)
            .SelectMany(shifts => OverlappingPairs(shifts.OrderBy(shift => shift.Period!.Start).ToList()))
            .Select(pair => new Violation(
                RuleKind.DoubleBooking,
                pair.Later.Date,
                [pair.Later.EmployeeId],
                [pair.Earlier.AssignmentId, pair.Later.AssignmentId]));
    }

    private static IEnumerable<(ScheduledShift Earlier, ScheduledShift Later)> OverlappingPairs(List<ScheduledShift> shifts) =>
        shifts.SelectMany((earlier, index) => shifts
            .Skip(index + 1)
            .Where(later => earlier.Period!.Overlaps(later.Period!))
            .Select(later => (earlier, later)));
}
