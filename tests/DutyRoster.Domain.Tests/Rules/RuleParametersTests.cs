using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class RuleParametersTests
{
    [Fact]
    public void Constructor_PositiveValues_KeepsValues()
    {
        var parameters = new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

        Assert.Equal(TimeSpan.FromHours(11), parameters.MinimumRest);
        Assert.Equal(TimeSpan.FromHours(10), parameters.MaximumDailyWorkingTime);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_MinimumRestNotPositive_ThrowsArgumentOutOfRangeException(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RuleParameters(TimeSpan.FromMinutes(minutes), TimeSpan.FromHours(10)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_MaximumDailyWorkingTimeNotPositive_ThrowsArgumentOutOfRangeException(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void Equals_SameValues_ReturnsTrue()
    {
        var first = new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromHours(10));
        var second = new RuleParameters(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

        Assert.Equal(first, second);
    }
}
