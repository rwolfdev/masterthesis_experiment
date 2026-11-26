using System.Globalization;
using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// An ISO 8601 calendar week from Monday to Sunday (K-6). There is one plan per week.
/// </summary>
public sealed record IsoWeek
{
    private const int MinYear = 1;
    private const int MaxYear = 9998;
    private const int DaysPerWeek = 7;

    private IsoWeek(int year, int number)
    {
        Year = year;
        Number = number;
    }

    /// <summary>
    /// Gets the ISO year the week belongs to; it can differ from the calendar year of some of its days.
    /// </summary>
    public int Year { get; }

    /// <summary>
    /// Gets the week number within the ISO year, from 1 to 52 or 53.
    /// </summary>
    public int Number { get; }

    /// <summary>
    /// Gets the first day of the week.
    /// </summary>
    public DateOnly Monday => DateOnly.FromDateTime(ISOWeek.ToDateTime(Year, Number, DayOfWeek.Monday));

    /// <summary>
    /// Gets the last day of the week.
    /// </summary>
    public DateOnly Sunday => Monday.AddDays(DaysPerWeek - 1);

    /// <summary>
    /// Gets the seven days of the week from Monday to Sunday.
    /// </summary>
    public IReadOnlyList<DateOnly> Days => Enumerable.Range(0, DaysPerWeek).Select(Monday.AddDays).ToList();

    /// <summary>
    /// Gets the week before this week.
    /// </summary>
    public IsoWeek Previous => FromDate(Monday.AddDays(-DaysPerWeek));

    /// <summary>
    /// Gets the week after this week.
    /// </summary>
    public IsoWeek Next => FromDate(Monday.AddDays(DaysPerWeek));

    /// <summary>
    /// Creates a week from ISO year and week number, e.g. as entered by the user.
    /// </summary>
    /// <param name="year">The ISO year, from 1 to 9998.</param>
    /// <param name="number">The week number; it must exist in that ISO year.</param>
    /// <returns>The week, or <see cref="IsoWeekErrors.Invalid"/>.</returns>
    public static Result<IsoWeek> Create(int year, int number)
    {
        if (year is < MinYear or > MaxYear || number < 1 || number > ISOWeek.GetWeeksInYear(year))
        {
            return Result.Failure<IsoWeek>(IsoWeekErrors.Invalid);
        }

        return Result.Success(new IsoWeek(year, number));
    }

    /// <summary>
    /// Gets the week that contains the given day.
    /// </summary>
    /// <param name="date">The day.</param>
    /// <returns>The week of the day.</returns>
    public static IsoWeek FromDate(DateOnly date)
    {
        var dateTime = date.ToDateTime(TimeOnly.MinValue);
        return new IsoWeek(ISOWeek.GetYear(dateTime), ISOWeek.GetWeekOfYear(dateTime));
    }

    /// <summary>
    /// Determines whether the given day lies in this week.
    /// </summary>
    /// <param name="date">The day.</param>
    /// <returns><see langword="true"/> if the day is between Monday and Sunday of this week; otherwise <see langword="false"/>.</returns>
    public bool Contains(DateOnly date) => date >= Monday && date <= Sunday;
}
