namespace DutyRoster.Domain.Rules;

/// <summary>
/// The rules of the rule check (product spec section 4).
/// </summary>
public enum RuleKind
{
    /// <summary>
    /// Rule 1: an employee is assigned to work shifts whose periods overlap (K-3).
    /// </summary>
    DoubleBooking,

    /// <summary>
    /// Rule 2: the rest time between two work shifts of an employee is less than the minimum rest.
    /// </summary>
    MinimumRest,

    /// <summary>
    /// Rule 3: the working time of an employee on a calendar day exceeds the maximum daily working time.
    /// </summary>
    MaximumDailyWorkingTime,

    /// <summary>
    /// Rule 4: an employee is assigned on a day covered by one of their absences (K-8).
    /// </summary>
    AssignmentDuringAbsence,

    /// <summary>
    /// Rule 5: nobody or more than one employee is assigned to the on-call duty of a day.
    /// </summary>
    OnCallCoverage,
}
