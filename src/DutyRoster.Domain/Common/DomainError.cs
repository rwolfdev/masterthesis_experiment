namespace DutyRoster.Domain.Common;

/// <summary>
/// An expected, language-neutral error identified by a code such as <c>Qualification.NameRequired</c>.
/// </summary>
/// <param name="Code">The language-neutral error code; the user interface maps it to a display text.</param>
public sealed record DomainError(string Code);
