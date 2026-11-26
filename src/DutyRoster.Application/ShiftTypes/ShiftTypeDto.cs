using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.ShiftTypes;

/// <summary>
/// A shift type as shown to the user.
/// </summary>
/// <param name="Id">The id of the shift type.</param>
/// <param name="Name">The name of the shift type.</param>
/// <param name="Kind">Work shift or the all-day on-call duty.</param>
/// <param name="Start">The start time of a work shift; <see langword="null"/> for the on-call duty.</param>
/// <param name="End">The end time of a work shift; <see langword="null"/> for the on-call duty.</param>
/// <param name="Duration">The length of a work shift including the part after midnight; zero for the on-call duty.</param>
/// <param name="CrossesMidnight">Whether a work shift ends on the next calendar day.</param>
/// <param name="RequiredStaff">The number of persons needed per day; <see langword="null"/> for the on-call duty.</param>
public sealed record ShiftTypeDto(
    Guid Id,
    string Name,
    ShiftKind Kind,
    TimeOnly? Start,
    TimeOnly? End,
    TimeSpan Duration,
    bool CrossesMidnight,
    int? RequiredStaff)
{
    /// <summary>
    /// Gets a value indicating whether this is the system-defined, all-day on-call duty.
    /// </summary>
    public bool IsOnCall => Kind == ShiftKind.OnCall;
}
