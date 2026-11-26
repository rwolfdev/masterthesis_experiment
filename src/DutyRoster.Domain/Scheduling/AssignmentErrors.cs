using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The expected errors of <see cref="Assignment"/> use cases.
/// </summary>
public static class AssignmentErrors
{
    /// <summary>
    /// No assignment with the given id exists.
    /// </summary>
    public static readonly DomainError NotFound = new("Assignment.NotFound");

    /// <summary>
    /// A work shift was expected, but the shift type is the on-call duty, which is assigned separately.
    /// </summary>
    public static readonly DomainError WorkShiftRequired = new("Assignment.WorkShiftRequired");
}
