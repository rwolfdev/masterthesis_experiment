using DutyRoster.Domain.Absences;

namespace DutyRoster.Web.Display;

/// <summary>
/// Maps the kinds of absences to German display texts.
/// </summary>
public static class AbsenceKindTexts
{
    /// <summary>
    /// Gets all kinds in display order with their German text, e.g. for a selection.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<AbsenceKind, string>> All { get; } =
    [
        new(AbsenceKind.Vacation, "Urlaub"),
        new(AbsenceKind.Sickness, "Krankheit"),
        new(AbsenceKind.Other, "Sonstiges"),
    ];

    /// <summary>
    /// Gets the German text of a kind.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The German text.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined kind.</exception>
    public static string For(AbsenceKind kind) =>
        All.FirstOrDefault(entry => entry.Key == kind).Value
        ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown absence kind.");
}
