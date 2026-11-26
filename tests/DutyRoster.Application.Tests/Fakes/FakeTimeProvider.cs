namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// A clock fixed at a given local time in UTC, so tests do not depend on the current date.
/// </summary>
internal sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => utcNow;
}
