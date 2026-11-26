using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The expected errors of <see cref="IsoWeek"/>.
/// </summary>
public static class IsoWeekErrors
{
    /// <summary>
    /// The year is outside the supported range or the week number does not exist in that ISO year.
    /// </summary>
    public static readonly DomainError Invalid = new("IsoWeek.Invalid");
}
