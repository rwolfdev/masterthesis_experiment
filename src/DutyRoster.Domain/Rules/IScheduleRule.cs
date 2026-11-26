namespace DutyRoster.Domain.Rules;

/// <summary>
/// A rule of the rule check (product spec section 4).
/// </summary>
public interface IScheduleRule
{
    /// <summary>
    /// Evaluates the rule on all shifts of the context, including those of the previous and next week.
    /// The <see cref="ScheduleChecker"/> keeps only the violations related to the checked week (A-4).
    /// </summary>
    /// <param name="context">The data to evaluate.</param>
    /// <returns>The violations found.</returns>
    IEnumerable<Violation> Evaluate(ScheduleContext context);
}
