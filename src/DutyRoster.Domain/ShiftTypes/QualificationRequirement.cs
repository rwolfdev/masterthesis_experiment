namespace DutyRoster.Domain.ShiftTypes;

/// <summary>
/// The minimum number of persons with a catalog qualification that a work shift type needs on each day (CR-1).
/// It is validated in the context of its <see cref="ShiftType"/> (CR-2).
/// </summary>
/// <param name="QualificationId">The id of the required qualification.</param>
/// <param name="MinimumCount">The minimum number of qualified persons.</param>
public sealed record QualificationRequirement(Guid QualificationId, int MinimumCount);
