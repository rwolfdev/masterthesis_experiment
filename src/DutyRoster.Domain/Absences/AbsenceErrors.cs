using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Absences;

/// <summary>
/// The expected errors of <see cref="Absence"/>.
/// </summary>
public static class AbsenceErrors
{
    /// <summary>
    /// The first day of the absence is missing.
    /// </summary>
    public static readonly DomainError FromRequired = new("Absence.FromRequired");

    /// <summary>
    /// The last day of the absence is missing.
    /// </summary>
    public static readonly DomainError ToRequired = new("Absence.ToRequired");

    /// <summary>
    /// The last day lies before the first day (A-7).
    /// </summary>
    public static readonly DomainError ToBeforeFrom = new("Absence.ToBeforeFrom");

    /// <summary>
    /// The kind of the absence is missing or not one of the defined kinds.
    /// </summary>
    public static readonly DomainError KindRequired = new("Absence.KindRequired");

    /// <summary>
    /// No absence with the given id exists.
    /// </summary>
    public static readonly DomainError NotFound = new("Absence.NotFound");
}
