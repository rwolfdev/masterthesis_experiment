namespace DutyRoster.Domain.Absences;

/// <summary>
/// The kind of an absence (product spec 3.6).
/// </summary>
public enum AbsenceKind
{
    /// <summary>
    /// Vacation.
    /// </summary>
    Vacation,

    /// <summary>
    /// Sickness.
    /// </summary>
    Sickness,

    /// <summary>
    /// Any other reason.
    /// </summary>
    Other,
}
