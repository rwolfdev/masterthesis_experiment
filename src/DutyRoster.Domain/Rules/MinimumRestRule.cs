namespace DutyRoster.Domain.Rules;

/// <summary>
/// Rule 2, minimum rest: the rest time between a work shift and the next work shift of the same employee is less
/// than <see cref="RuleParameters.MinimumRest"/>. The rest time is measured across day and week boundaries
/// (US-10 AK 3) and also between shifts on the same day, including shifts that directly follow each other (R-10).
/// The on-call duty is not considered (A-3).
/// </summary>
public sealed class MinimumRestRule : IScheduleRule
{
    /// <summary>
    /// Reports a violation for each work shift whose next work shift of the same employee begins less than the
    /// minimum rest after its end. The next shift is the earliest one that begins at or after the end (R-11), so
    /// overlapping shifts are left to rule 1 (A-2). The day of a violation is the day the next shift begins on;
    /// both assignments are marked (AN-5).
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    public IEnumerable<Violation> Evaluate(ScheduleContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var minimumRest = context.Parameters.MinimumRest;
        return context.WorkShifts
            .GroupBy(shift => shift.EmployeeId)
            .SelectMany(shifts => ShortRests(shifts.ToList(), minimumRest))
            .Select(pair => new Violation(
                RuleKind.MinimumRest,
                pair.Next.Date,
                [pair.Next.EmployeeId],
                [pair.Previous.AssignmentId, pair.Next.AssignmentId]));
    }

    private static IEnumerable<(ScheduledShift Previous, ScheduledShift Next)> ShortRests(
        List<ScheduledShift> shifts, TimeSpan minimumRest)
    {
        foreach (var previous in shifts)
        {
            var end = previous.Period!.End;
            var following = shifts.Where(shift => shift.Period!.Start >= end).ToList();
            if (following.Count == 0)
            {
                continue;
            }

            // Several shifts can begin at the same moment (double booking); each of them is a next shift.
            var nextStart = following.Min(shift => shift.Period!.Start);
            if (nextStart - end >= minimumRest)
            {
                continue;
            }

            foreach (var next in following.Where(shift => shift.Period!.Start == nextStart))
            {
                yield return (previous, next);
            }
        }
    }
}
