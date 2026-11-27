namespace DutyRoster.Web.Pages.ShiftTypes;

/// <summary>
/// The input for one catalog qualification in the shift type form: whether it is required and how many qualified
/// persons are needed at least (US-16 AK 1).
/// </summary>
public sealed class RequirementInput
{
    /// <summary>
    /// Gets or sets the id of the qualification.
    /// </summary>
    public Guid QualificationId { get; set; }

    /// <summary>
    /// Gets or sets the name of the qualification; it is only displayed and taken from the catalog.
    /// </summary>
    public string QualificationName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the qualification is required.
    /// </summary>
    public bool IsRequired { get; set; }

    /// <summary>
    /// Gets or sets the entered minimum number; empty if the input could not be read as a whole number.
    /// </summary>
    public int? MinimumCount { get; set; }
}
