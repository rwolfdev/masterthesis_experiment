using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Tests.Scheduling;

public sealed class IsoWeekTests
{
    [Fact]
    public void Create_ValidWeek_ReturnsWeekFromMondayToSunday()
    {
        var week = IsoWeek.Create(2026, 48).Value;

        Assert.Equal(2026, week.Year);
        Assert.Equal(48, week.Number);
        Assert.Equal(new DateOnly(2026, 11, 23), week.Monday);
        Assert.Equal(new DateOnly(2026, 11, 29), week.Sunday);
    }

    [Fact]
    public void Days_AnyWeek_ReturnsSevenConsecutiveDaysFromMonday()
    {
        var days = IsoWeek.Create(2026, 48).Value.Days;

        Assert.Equal(7, days.Count);
        Assert.Equal(DayOfWeek.Monday, days[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, days[6].DayOfWeek);
        Assert.Equal(Enumerable.Range(0, 7).Select(offset => new DateOnly(2026, 11, 23).AddDays(offset)), days);
    }

    [Fact]
    public void Create_Week1Of2026_StartsInPreviousCalendarYear()
    {
        var week = IsoWeek.Create(2026, 1).Value;

        Assert.Equal(new DateOnly(2025, 12, 29), week.Monday);
    }

    [Fact]
    public void Create_Week53InYearWith53Weeks_Succeeds()
    {
        var week = IsoWeek.Create(2026, 53).Value;

        Assert.Equal(new DateOnly(2026, 12, 28), week.Monday);
        Assert.Equal(new DateOnly(2027, 1, 3), week.Sunday);
    }

    [Theory]
    [InlineData(2025, 53)]
    [InlineData(2026, 0)]
    [InlineData(2026, 54)]
    [InlineData(0, 10)]
    [InlineData(9999, 10)]
    public void Create_NonExistingWeek_ReturnsInvalid(int year, int number)
    {
        Assert.Equal(IsoWeekErrors.Invalid, IsoWeek.Create(year, number).Error);
    }

    [Theory]
    [InlineData(2026, 11, 23)]
    [InlineData(2026, 11, 26)]
    [InlineData(2026, 11, 29)]
    public void FromDate_DayInWeek_ReturnsThatWeek(int year, int month, int day)
    {
        Assert.Equal(IsoWeek.Create(2026, 48).Value, IsoWeek.FromDate(new DateOnly(year, month, day)));
    }

    [Fact]
    public void FromDate_FirstDaysOfJanuaryInLastIsoWeek_ReturnsWeekOfPreviousIsoYear()
    {
        var week = IsoWeek.FromDate(new DateOnly(2027, 1, 2));

        Assert.Equal(IsoWeek.Create(2026, 53).Value, week);
    }

    [Fact]
    public void Previous_FirstWeekOfYear_ReturnsLastWeekOfPreviousYear()
    {
        Assert.Equal(IsoWeek.Create(2025, 52).Value, IsoWeek.Create(2026, 1).Value.Previous);
    }

    [Fact]
    public void Next_LastWeekOfYear_ReturnsFirstWeekOfNextYear()
    {
        Assert.Equal(IsoWeek.Create(2027, 1).Value, IsoWeek.Create(2026, 53).Value.Next);
    }

    [Fact]
    public void Next_ThenPrevious_ReturnsSameWeek()
    {
        var week = IsoWeek.Create(2026, 48).Value;

        Assert.Equal(week, week.Next.Previous);
    }

    [Theory]
    [InlineData(23, true)]
    [InlineData(29, true)]
    [InlineData(22, false)]
    [InlineData(30, false)]
    public void Contains_Day_ReturnsWhetherDayIsBetweenMondayAndSunday(int dayOfNovember, bool expected)
    {
        var week = IsoWeek.Create(2026, 48).Value;

        Assert.Equal(expected, week.Contains(new DateOnly(2026, 11, dayOfNovember)));
    }
}
