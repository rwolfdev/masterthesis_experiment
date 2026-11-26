using DutyRoster.Domain.Rules;

namespace DutyRoster.Web.Display;

/// <summary>
/// Maps the rules of the rule check to German display texts (product spec section 4).
/// </summary>
public static class RuleTexts
{
    private static readonly Dictionary<RuleKind, string> Texts = new()
    {
        [RuleKind.DoubleBooking] = "Doppelbelegung",
        [RuleKind.MinimumRest] = "Mindestruhezeit",
        [RuleKind.MaximumDailyWorkingTime] = "Maximale Tagesarbeitszeit",
        [RuleKind.AssignmentDuringAbsence] = "Einsatz während Abwesenheit",
        [RuleKind.OnCallCoverage] = "Rufdienstlücke",
    };

    /// <summary>
    /// Gets the German name of a rule.
    /// </summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The German name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="rule"/> is not a defined rule.</exception>
    public static string For(RuleKind rule) =>
        Texts.TryGetValue(rule, out var text)
            ? text
            : throw new ArgumentOutOfRangeException(nameof(rule), rule, "Unknown rule.");
}
