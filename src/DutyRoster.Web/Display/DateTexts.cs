using System.Globalization;

namespace DutyRoster.Web.Display;

/// <summary>
/// Formats dates for German display, independent of the server culture.
/// </summary>
public static class DateTexts
{
    private static readonly string[] DayAbbreviations = ["So", "Mo", "Di", "Mi", "Do", "Fr", "Sa"];

    /// <summary>
    /// Formats a date as day, month and year, e.g. <c>23.11.2026</c>.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns>The formatted date.</returns>
    public static string FormatDate(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a date as abbreviated weekday with day and month, e.g. <c>Mo 23.11.</c>.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns>The formatted day.</returns>
    public static string FormatDay(DateOnly date) =>
        $"{DayAbbreviations[(int)date.DayOfWeek]} {date.ToString("dd.MM.", CultureInfo.InvariantCulture)}";

    /// <summary>
    /// Formats a date as ISO value for form fields, e.g. <c>2026-11-23</c>.
    /// </summary>
    /// <param name="date">The date.</param>
    /// <returns>The formatted date.</returns>
    public static string FormatIsoDate(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
