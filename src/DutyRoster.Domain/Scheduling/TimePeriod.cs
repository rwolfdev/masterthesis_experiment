namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// A period of local wall-clock time without time zone (AN-1), used as the actual time of a work shift.
/// The period is half-open: it contains <see cref="Start"/> but not <see cref="End"/>.
/// </summary>
public sealed record TimePeriod
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TimePeriod"/> class.
    /// </summary>
    /// <param name="start">The first moment of the period.</param>
    /// <param name="end">The moment the period ends; it must be after <paramref name="start"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="end"/> is not after <paramref name="start"/>.</exception>
    public TimePeriod(DateTime start, DateTime end)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(end, start);

        Start = start;
        End = end;
    }

    /// <summary>
    /// Gets the first moment of the period.
    /// </summary>
    public DateTime Start { get; }

    /// <summary>
    /// Gets the moment the period ends; it is not part of the period.
    /// </summary>
    public DateTime End { get; }

    /// <summary>
    /// Gets the length of the period.
    /// </summary>
    public TimeSpan Duration => End - Start;

    /// <summary>
    /// Determines whether two periods share at least one moment. Periods that only touch,
    /// such as 06:00–10:00 and 10:00–14:00, do not overlap (US-9 AK 2).
    /// </summary>
    /// <param name="other">The other period.</param>
    /// <returns><see langword="true"/> if the periods overlap; otherwise <see langword="false"/>.</returns>
    public bool Overlaps(TimePeriod other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Start < other.End && other.Start < End;
    }
}
