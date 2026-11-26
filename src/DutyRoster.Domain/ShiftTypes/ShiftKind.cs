namespace DutyRoster.Domain.ShiftTypes;

/// <summary>
/// The kind of a shift type.
/// </summary>
public enum ShiftKind
{
    /// <summary>
    /// A work shift with start, end and required staff; its time counts as working time.
    /// </summary>
    Work,

    /// <summary>
    /// The system-defined, all-day on-call duty without times; it does not count as working time (K-1, K-7).
    /// </summary>
    OnCall,
}
