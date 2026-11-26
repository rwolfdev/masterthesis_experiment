namespace DutyRoster.Domain.Rules;

/// <summary>
/// The result of the rule check of one week.
/// </summary>
public sealed class CheckResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckResult"/> class.
    /// </summary>
    /// <param name="violations">The violations related to the week.</param>
    /// <exception cref="ArgumentNullException"><paramref name="violations"/> is <see langword="null"/>.</exception>
    public CheckResult(IEnumerable<Violation> violations)
    {
        ArgumentNullException.ThrowIfNull(violations);
        Violations = violations.ToList();
    }

    /// <summary>
    /// Gets the violations related to the week.
    /// </summary>
    public IReadOnlyList<Violation> Violations { get; }

    /// <summary>
    /// Gets a value indicating whether the week has at least one violation, including on-call gaps.
    /// </summary>
    public bool HasViolations => Violations.Count > 0;
}
