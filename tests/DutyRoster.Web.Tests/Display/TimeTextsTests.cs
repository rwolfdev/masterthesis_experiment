using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class TimeTextsTests
{
    [Theory]
    [InlineData(6, 0, "06:00")]
    [InlineData(22, 30, "22:30")]
    [InlineData(0, 0, "00:00")]
    public void FormatTime_TimeOfDay_ReturnsHoursAndMinutes(int hour, int minute, string expected)
    {
        Assert.Equal(expected, TimeTexts.FormatTime(new TimeOnly(hour, minute)));
    }

    [Theory]
    [InlineData(8, 0, "8 h")]
    [InlineData(8, 30, "8 h 30 min")]
    [InlineData(0, 45, "0 h 45 min")]
    [InlineData(23, 59, "23 h 59 min")]
    public void FormatDuration_Duration_ReturnsHoursAndMinutes(int hours, int minutes, string expected)
    {
        Assert.Equal(expected, TimeTexts.FormatDuration(new TimeSpan(hours, minutes, 0)));
    }
}
