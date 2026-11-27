using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.ShiftTypes;

/// <summary>
/// The expected errors of <see cref="ShiftType"/>.
/// </summary>
public static class ShiftTypeErrors
{
    /// <summary>
    /// The name is missing or consists only of white space.
    /// </summary>
    public static readonly DomainError NameRequired = new("ShiftType.NameRequired");

    /// <summary>
    /// Another shift type already has the same name (see <see cref="ShiftType.HasName"/>).
    /// </summary>
    public static readonly DomainError NameNotUnique = new("ShiftType.NameNotUnique");

    /// <summary>
    /// The start time of a work shift is missing.
    /// </summary>
    public static readonly DomainError StartRequired = new("ShiftType.StartRequired");

    /// <summary>
    /// The end time of a work shift is missing.
    /// </summary>
    public static readonly DomainError EndRequired = new("ShiftType.EndRequired");

    /// <summary>
    /// Start and end time of a work shift are equal (A-7).
    /// </summary>
    public static readonly DomainError StartEqualsEnd = new("ShiftType.StartEqualsEnd");

    /// <summary>
    /// The required staff is missing or less than one (A-7).
    /// </summary>
    public static readonly DomainError RequiredStaffInvalid = new("ShiftType.RequiredStaffInvalid");

    /// <summary>
    /// The minimum number of a qualification requirement is less than one (CR-2).
    /// </summary>
    public static readonly DomainError RequirementMinimumCountInvalid = new("ShiftType.RequirementMinimumCountInvalid");

    /// <summary>
    /// The minimum number of a qualification requirement exceeds the required staff (CR-2).
    /// </summary>
    public static readonly DomainError RequirementExceedsRequiredStaff = new("ShiftType.RequirementExceedsRequiredStaff");

    /// <summary>
    /// The same qualification is required more than once (CR-1).
    /// </summary>
    public static readonly DomainError RequirementDuplicate = new("ShiftType.RequirementDuplicate");

    /// <summary>
    /// At least one of the required qualifications does not exist in the catalog.
    /// </summary>
    public static readonly DomainError RequirementQualificationNotFound = new("ShiftType.RequirementQualificationNotFound");

    /// <summary>
    /// The on-call shift type is system-defined and cannot be changed (AN-4).
    /// </summary>
    public static readonly DomainError OnCallNotEditable = new("ShiftType.OnCallNotEditable");

    /// <summary>
    /// No shift type with the given id exists.
    /// </summary>
    public static readonly DomainError NotFound = new("ShiftType.NotFound");
}
