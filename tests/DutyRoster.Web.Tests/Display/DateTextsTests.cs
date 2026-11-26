using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class DateTextsTests
{
    [Fact]
    public void FormatDate_Date_ReturnsGermanDate()
    {
        Assert.Equal("03.01.2027", DateTexts.FormatDate(new DateOnly(2027, 1, 3)));
    }

    [Theory]
    [InlineData(23, "Mo 23.11.")]
    [InlineData(25, "Mi 25.11.")]
    [InlineData(29, "So 29.11.")]
    public void FormatDay_Date_ReturnsGermanWeekdayAbbreviationWithDayAndMonth(int day, string expected)
    {
        Assert.Equal(expected, DateTexts.FormatDay(new DateOnly(2026, 11, day)));
    }

    [Fact]
    public void FormatIsoDate_Date_ReturnsIsoFormat()
    {
        Assert.Equal("2026-11-05", DateTexts.FormatIsoDate(new DateOnly(2026, 11, 5)));
    }
}
