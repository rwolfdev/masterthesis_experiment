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
/// <param name="QualificationRequirements">
/// The qualification requirements, sorted by qualification name; empty for the on-call duty (CR-1, CR-5).
/// </param>
public sealed record ShiftTypeDto(
    Guid Id,
    string Name,
    ShiftKind Kind,
    TimeOnly? Start,
    TimeOnly? End,
    TimeSpan Duration,
    bool CrossesMidnight,
    int? RequiredStaff,
    IReadOnlyList<QualificationRequirementDto> QualificationRequirements)
{
    /// <summary>
    /// Gets a value indicating whether this is the system-defined, all-day on-call duty.
    /// </summary>
    public bool IsOnCall => Kind == ShiftKind.OnCall;

    /// <summary>
    /// Determines whether two shift types have the same values; the requirements are compared by content.
    /// </summary>
    /// <param name="other">The shift type to compare with.</param>
    /// <returns><see langword="true"/> if all values are equal; otherwise <see langword="false"/>.</returns>
    public bool Equals(ShiftTypeDto? other) =>
        other is not null
        && Id == other.Id
        && Name == other.Name
        && Kind == other.Kind
        && Start == other.Start
        && End == other.End
        && Duration == other.Duration
        && CrossesMidnight == other.CrossesMidnight
        && RequiredStaff == other.RequiredStaff
        && QualificationRequirements.SequenceEqual(other.QualificationRequirements);

    /// <inheritdoc />
    public override int GetHashCode() =>
        HashCode.Combine(Id, Name, Kind, Start, End, Duration, CrossesMidnight, RequiredStaff);
}

/// <summary>
/// A qualification requirement of a shift type as shown to the user.
/// </summary>
/// <param name="QualificationId">The id of the required qualification.</param>
/// <param name="QualificationName">The name of the required qualification.</param>
/// <param name="MinimumCount">The minimum number of qualified persons per day.</param>
public sealed record QualificationRequirementDto(Guid QualificationId, string QualificationName, int MinimumCount);
