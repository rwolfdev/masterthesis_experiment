using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Web.Display;

/// <summary>
/// Maps the language-neutral error codes of the domain and application layers to German display texts.
/// </summary>
public static class ErrorTexts
{
    private const string Fallback = "Die Eingabe konnte nicht gespeichert werden.";

    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        [QualificationErrors.NameRequired.Code] = "Bitte geben Sie einen Namen ein.",
        [QualificationErrors.NameNotUnique.Code] = "Eine Qualifikation mit diesem Namen ist bereits vorhanden.",
        [QualificationErrors.NotFound.Code] = "Die Qualifikation wurde nicht gefunden.",
        [EmployeeErrors.NameRequired.Code] = "Bitte geben Sie einen Namen ein.",
        [EmployeeErrors.NotFound.Code] = "Die Person wurde nicht gefunden.",
        [EmployeeErrors.QualificationNotFound.Code] = "Mindestens eine ausgewählte Qualifikation ist nicht vorhanden.",
    };

    /// <summary>
    /// Gets the German display text of an error.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The German text, or a generic German text for an unmapped error code.</returns>
    public static string For(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Texts.GetValueOrDefault(error.Code, Fallback);
    }
}
