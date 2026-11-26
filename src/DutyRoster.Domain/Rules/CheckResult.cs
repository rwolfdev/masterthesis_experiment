namespace DutyRoster.Domain.Rules;

/// <summary>
/// The result of the rule check of one week: its violations and its understaffing.
/// </summary>
public sealed class CheckResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckResult"/> class without understaffing.
    /// </summary>
    /// <param name="violations">The violations related to the week.</param>
    /// <exception cref="ArgumentNullException"><paramref name="violations"/> is <see langword="null"/>.</exception>
    public CheckResult(IEnumerable<Violation> violations)
        : this(violations, [])
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckResult"/> class.
    /// </summary>
    /// <param name="violations">The violations related to the week.</param>
    /// <param name="shortfalls">The understaffing of the week.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public CheckResult(IEnumerable<Violation> violations, IEnumerable<StaffingShortfall> shortfalls)
    {
        ArgumentNullException.ThrowIfNull(violations);
        ArgumentNullException.ThrowIfNull(shortfalls);

        Violations = violations.ToList();
        Shortfalls = shortfalls.ToList();
    }

    /// <summary>
    /// Gets the violations related to the week.
    /// </summary>
    public IReadOnlyList<Violation> Violations { get; }

    /// <summary>
    /// Gets the understaffing of the week; it is not a violation (product spec 3.7).
    /// </summary>
    public IReadOnlyList<StaffingShortfall> Shortfalls { get; }

    /// <summary>
    /// Gets a value indicating whether the week has at least one violation, including on-call gaps.
    /// Understaffing does not count.
    /// </summary>
    public bool HasViolations => Violations.Count > 0;
}
