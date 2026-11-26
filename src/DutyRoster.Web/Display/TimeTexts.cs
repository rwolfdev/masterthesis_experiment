using System.Globalization;

namespace DutyRoster.Web.Display;

/// <summary>
/// Formats times and durations for German display.
/// </summary>
public static class TimeTexts
{
    /// <summary>
    /// Formats a time of day as hours and minutes, e.g. <c>06:00</c>.
    /// </summary>
    /// <param name="time">The time of day.</param>
    /// <returns>The formatted time.</returns>
    public static string FormatTime(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>
    /// Formats a duration in hours and minutes, e.g. <c>8 h</c> or <c>8 h 30 min</c>.
    /// </summary>
    /// <param name="duration">The duration.</param>
    /// <returns>The formatted duration.</returns>
    public static string FormatDuration(TimeSpan duration)
    {
        var hours = (int)duration.TotalHours;
        return duration.Minutes == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours} h")
            : string.Create(CultureInfo.InvariantCulture, $"{hours} h {duration.Minutes} min");
    }
}
