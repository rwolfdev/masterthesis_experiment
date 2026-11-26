namespace DutyRoster.Domain.Rules;

/// <summary>
/// The project parameters used by the schedule rules.
/// </summary>
public sealed record RuleParameters
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RuleParameters"/> class.
    /// </summary>
    /// <param name="minimumRest">The minimum rest time between two work shifts of the same person.</param>
    /// <param name="maximumDailyWorkingTime">The maximum working time of a person on one calendar day.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is zero or negative.</exception>
    public RuleParameters(TimeSpan minimumRest, TimeSpan maximumDailyWorkingTime)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(minimumRest, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maximumDailyWorkingTime, TimeSpan.Zero);

        MinimumRest = minimumRest;
        MaximumDailyWorkingTime = maximumDailyWorkingTime;
    }

    /// <summary>
    /// Gets the minimum rest time between two work shifts of the same person.
    /// </summary>
    public TimeSpan MinimumRest { get; }

    /// <summary>
    /// Gets the maximum working time of a person on one calendar day.
    /// </summary>
    public TimeSpan MaximumDailyWorkingTime { get; }
}
