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
    public void Constructor_NullViolations_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckResult(null!));
    }
}
