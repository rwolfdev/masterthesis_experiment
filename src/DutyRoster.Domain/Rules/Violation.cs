namespace DutyRoster.Domain.Rules;

/// <summary>
/// A violation of a rule, reported with the rule, the day and the affected employees (product spec 3.4), and
/// the involved assignments, which are marked in the plan.
/// </summary>
public sealed class Violation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Violation"/> class.
    /// </summary>
    /// <param name="rule">The violated rule.</param>
    /// <param name="date">The day of the violation.</param>
    /// <param name="employeeIds">The affected employees; empty for an on-call gap without anybody assigned (A-8).</param>
    /// <param name="assignmentIds">The involved assignments; empty if no assignment is involved.</param>
    /// <exception cref="ArgumentNullException">A list is <see langword="null"/>.</exception>
    public Violation(RuleKind rule, DateOnly date, IEnumerable<Guid> employeeIds, IEnumerable<Guid> assignmentIds)
    {
        ArgumentNullException.ThrowIfNull(employeeIds);
        ArgumentNullException.ThrowIfNull(assignmentIds);

        Rule = rule;
        Date = date;
        EmployeeIds = employeeIds.Distinct().ToList();
        AssignmentIds = assignmentIds.Distinct().ToList();
    }

    /// <summary>
    /// Gets the violated rule.
    /// </summary>
    public RuleKind Rule { get; }

    /// <summary>
    /// Gets the day of the violation.
    /// </summary>
    public DateOnly Date { get; }

    /// <summary>
    /// Gets the distinct ids of the affected employees; empty for an on-call gap without anybody assigned (A-8).
    /// </summary>
    public IReadOnlyList<Guid> EmployeeIds { get; }

    /// <summary>
    /// Gets the distinct ids of the involved assignments, which are marked in the plan.
    /// </summary>
    public IReadOnlyList<Guid> AssignmentIds { get; }
}
