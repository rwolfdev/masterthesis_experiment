namespace DutyRoster.Domain.Rules;

/// <summary>
/// Understaffing of a work shift type on one day: fewer persons are assigned than required (product spec 3.4).
/// Understaffing is not a violation and does not prevent the approval of a plan (product spec 3.7).
/// </summary>
/// <param name="Date">The day.</param>
/// <param name="ShiftTypeId">The id of the work shift type.</param>
/// <param name="Actual">The number of distinct persons assigned.</param>
/// <param name="Required">The number of persons required.</param>
public sealed record StaffingShortfall(DateOnly Date, Guid ShiftTypeId, int Actual, int Required);
