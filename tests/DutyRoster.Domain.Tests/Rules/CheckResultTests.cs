using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class CheckResultTests
{
    [Fact]
    public void HasViolations_NoViolations_ReturnsFalse()
    {
        var result = new CheckResult([]);

        Assert.False(result.HasViolations);
    }

    [Fact]
    public void HasViolations_OneViolation_ReturnsTrue()
    {
        var result = new CheckResult([new Violation(RuleKind.OnCallCoverage, new DateOnly(2026, 11, 23), [], [])]);

        Assert.True(result.HasViolations);
    }

    [Fact]
    public void HasViolations_OnlyShortfalls_ReturnsFalse()
    {
        var result = new CheckResult([], [new StaffingShortfall(new DateOnly(2026, 11, 23), Guid.Parse("0193a000-0000-7000-8000-0000000000b1"), 0, 1)]);

        Assert.False(result.HasViolations);
        Assert.Single(result.Shortfalls);
    }

    [Fact]
    public void Constructor_WithoutShortfalls_HasNoShortfalls()
    {
        Assert.Empty(new CheckResult([]).Shortfalls);
    }

    [Fact]
    public void Constructor_NullShortfalls_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckResult([], null!));
    }

    [Fact]
    public void Constructor_NullViolations_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckResult(null!));
    }
}
