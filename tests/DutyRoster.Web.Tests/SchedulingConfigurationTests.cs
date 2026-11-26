using Microsoft.Extensions.Configuration;

namespace DutyRoster.Web.Tests;

public sealed class SchedulingConfigurationTests
{
    [Fact]
    public void ReadRuleParameters_ValidValues_ReturnsParameters()
    {
        var configuration = CreateConfiguration("08:30:00", "1.00:00:00");

        var parameters = SchedulingConfiguration.ReadRuleParameters(configuration);

        Assert.Equal(new TimeSpan(8, 30, 0), parameters.MinimumRest);
        Assert.Equal(TimeSpan.FromDays(1), parameters.MaximumDailyWorkingTime);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void ReadRuleParameters_MinimumRestMissing_ThrowsNamingKey(string? minimumRest)
    {
        var configuration = CreateConfiguration(minimumRest, "10:00:00");

        var exception = Assert.Throws<InvalidOperationException>(
            () => SchedulingConfiguration.ReadRuleParameters(configuration));

        Assert.Contains("Scheduling:MinimumRest", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadRuleParameters_MaximumDailyWorkingTimeMissing_ThrowsNamingKey()
    {
        var configuration = CreateConfiguration("11:00:00", null);

        var exception = Assert.Throws<InvalidOperationException>(
            () => SchedulingConfiguration.ReadRuleParameters(configuration));

        Assert.Contains("Scheduling:MaximumDailyWorkingTime", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("eleven hours")]
    [InlineData("25:00:00")]
    [InlineData("11:00:00 h")]
    public void ReadRuleParameters_InvalidFormat_ThrowsNamingKey(string minimumRest)
    {
        var configuration = CreateConfiguration(minimumRest, "10:00:00");

        var exception = Assert.Throws<InvalidOperationException>(
            () => SchedulingConfiguration.ReadRuleParameters(configuration));

        Assert.Contains("Scheduling:MinimumRest", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-01:00:00")]
    public void ReadRuleParameters_ValueNotPositive_ThrowsNamingKey(string maximumDailyWorkingTime)
    {
        var configuration = CreateConfiguration("11:00:00", maximumDailyWorkingTime);

        var exception = Assert.Throws<InvalidOperationException>(
            () => SchedulingConfiguration.ReadRuleParameters(configuration));

        Assert.Contains("Scheduling:MaximumDailyWorkingTime", exception.Message, StringComparison.Ordinal);
    }

    private static IConfiguration CreateConfiguration(string? minimumRest, string? maximumDailyWorkingTime) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Scheduling:MinimumRest"] = minimumRest,
                ["Scheduling:MaximumDailyWorkingTime"] = maximumDailyWorkingTime,
            })
            .Build();
}
