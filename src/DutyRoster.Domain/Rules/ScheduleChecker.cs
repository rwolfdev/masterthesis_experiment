using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Rules;

/// <summary>
/// Checks a week against all rules. A stateless, pure function without I/O (architecture section 4.4).
/// </summary>
public sealed class ScheduleChecker
{
    private readonly List<IScheduleRule> _rules;
    private readonly RuleParameters _parameters;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduleChecker"/> class.
    /// </summary>
    /// <param name="rules">The rules to evaluate.</param>
    /// <param name="parameters">The project parameters passed to the rules.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public ScheduleChecker(IEnumerable<IScheduleRule> rules, RuleParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(parameters);

        _rules = rules.ToList();
        _parameters = parameters;
    }

    /// <summary>
    /// Checks a week. A violation belongs to the week if its day lies in the week or at least one involved
    /// assignment lies in the week (A-4).
    /// </summary>
    /// <param name="week">The checked week.</param>
    /// <param name="shifts">The shifts of the checked week and of the previous and next week (K-6).</param>
    /// <param name="absences">The absences that cover days of these weeks.</param>
    /// <returns>The violations related to the week, sorted by day and rule.</returns>
    public CheckResult Check(IsoWeek week, IEnumerable<ScheduledShift> shifts, IEnumerable<Absence> absences)
    {
        var context = new ScheduleContext(week, shifts, absences, _parameters);
        var assignmentIdsInWeek = context.Shifts
            .Where(shift => week.Contains(shift.Date))
            .Select(shift => shift.AssignmentId)
            .ToHashSet();

        var violations = _rules
            .SelectMany(rule => rule.Evaluate(context))
            .Where(violation => week.Contains(violation.Date) || violation.AssignmentIds.Any(assignmentIdsInWeek.Contains))
            .OrderBy(violation => violation.Date)
            .ThenBy(violation => violation.Rule);

        return new CheckResult(violations);
    }
}
