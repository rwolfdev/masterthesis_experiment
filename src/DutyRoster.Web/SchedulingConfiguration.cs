using System.Globalization;
using DutyRoster.Domain.Rules;

namespace DutyRoster.Web;

/// <summary>
/// Reads the project parameters from the configuration section <c>Scheduling</c>.
/// </summary>
public static class SchedulingConfiguration
{
    /// <summary>
    /// The name of the configuration section that holds the project parameters.
    /// </summary>
    public const string SectionName = "Scheduling";

    /// <summary>
    /// Reads and validates the project parameters.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The validated project parameters.</returns>
    /// <exception cref="InvalidOperationException">A value is missing, not a valid time span or not greater than zero.</exception>
    public static RuleParameters ReadRuleParameters(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var section = configuration.GetSection(SectionName);
        return new RuleParameters(
            ReadPositiveTimeSpan(section, nameof(RuleParameters.MinimumRest)),
            ReadPositiveTimeSpan(section, nameof(RuleParameters.MaximumDailyWorkingTime)));
    }

    private static TimeSpan ReadPositiveTimeSpan(IConfigurationSection section, string key)
    {
        var path = ConfigurationPath.Combine(section.Path, key);
        var value = section[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"The configuration value '{path}' is not configured.");
        }

        // The constant format ([d.]hh:mm:ss) rejects ambiguous values such as "25:00:00".
        if (!TimeSpan.TryParseExact(value, "c", CultureInfo.InvariantCulture, out var timeSpan))
        {
            throw new InvalidOperationException(
                $"The configuration value '{path}' is not a valid time span in the format [d.]hh:mm:ss: '{value}'.");
        }

        if (timeSpan <= TimeSpan.Zero)
        {
            throw new InvalidOperationException($"The configuration value '{path}' must be greater than zero: '{value}'.");
        }

        return timeSpan;
    }
}
