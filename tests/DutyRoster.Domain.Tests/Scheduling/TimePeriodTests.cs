using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Tests.Scheduling;

public sealed class TimePeriodTests
{
    private static readonly DateOnly Day = new(2026, 11, 23);

    [Fact]
    public void Duration_StartAndEnd_ReturnsDifference()
    {
        var period = Period(6, 0, 14, 30);

        Assert.Equal(TimeSpan.FromHours(8.5), period.Duration);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(9)]
    public void Constructor_EndNotAfterStart_Throws(int endHour)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new TimePeriod(Day.ToDateTime(new TimeOnly(10, 0)), Day.ToDateTime(new TimeOnly(endHour, 0))));
    }

    [Fact]
    public void Overlaps_PeriodsSharingTime_ReturnsTrue()
    {
        Assert.True(Period(6, 0, 14, 0).Overlaps(Period(13, 0, 21, 0)));
    }

    [Fact]
    public void Overlaps_PeriodContainedInOther_ReturnsTrue()
    {
        Assert.True(Period(6, 0, 14, 0).Overlaps(Period(8, 0, 9, 0)));
    }

    [Fact]
    public void Overlaps_PeriodsOnlyTouching_ReturnsFalse()
    {
        Assert.False(Period(6, 0, 10, 0).Overlaps(Period(10, 0, 14, 0)));
        Assert.False(Period(10, 0, 14, 0).Overlaps(Period(6, 0, 10, 0)));
    }

    [Fact]
    public void Overlaps_SeparatePeriods_ReturnsFalse()
    {
        Assert.False(Period(6, 0, 10, 0).Overlaps(Period(12, 0, 14, 0)));
    }

    [Fact]
    public void Overlaps_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Period(6, 0, 10, 0).Overlaps(null!));
    }

    private static TimePeriod Period(int startHour, int startMinute, int endHour, int endMinute) =>
        new(Day.ToDateTime(new TimeOnly(startHour, startMinute)), Day.ToDateTime(new TimeOnly(endHour, endMinute)));
}
