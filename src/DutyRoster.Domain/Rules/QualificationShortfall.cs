namespace DutyRoster.Domain.Rules;

/// <summary>
/// A missing qualification of a work shift type on one day: fewer qualified persons are assigned than the
/// qualification requirement demands (CR-1). It is neither a violation nor an understaffing; it prevents the
/// approval unless the week allows it (R-16, R-18).
/// </summary>
/// <param name="Date">The day.</param>
/// <param name="ShiftTypeId">The id of the work shift type.</param>
/// <param name="QualificationId">The id of the required qualification.</param>
/// <param name="Actual">The number of distinct assigned persons with the qualification.</param>
/// <param name="Required">The minimum number of qualified persons.</param>
public sealed record QualificationShortfall(DateOnly Date, Guid ShiftTypeId, Guid QualificationId, int Actual, int Required);
