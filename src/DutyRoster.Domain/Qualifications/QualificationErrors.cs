using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Qualifications;

/// <summary>
/// The expected errors of <see cref="Qualification"/>.
/// </summary>
public static class QualificationErrors
{
    /// <summary>
    /// The name is missing or consists only of white space.
    /// </summary>
    public static readonly DomainError NameRequired = new("Qualification.NameRequired");

    /// <summary>
    /// Another qualification already has the same name (see <see cref="Qualification.HasName"/>).
    /// </summary>
    public static readonly DomainError NameNotUnique = new("Qualification.NameNotUnique");
}
