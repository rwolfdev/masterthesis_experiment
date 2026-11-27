using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class CheckResultQualificationTests
{
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly Guid ShiftTypeId = Guid.Parse("0193a000-0000-7000-8000-0000000000b1");
    private static readonly Guid QualificationId = Guid.Parse("0193a000-0000-7000-8000-0000000000d1");

    [Fact]
    public void HasQualificationShortfalls_WithMissingQualification_IsTrueAndHasNoViolations()
    {
        var result = new CheckResult([], [], [new QualificationShortfall(Monday, ShiftTypeId, QualificationId, 0, 1)]);

        Assert.True(result.HasQualificationShortfalls);
        Assert.False(result.HasViolations);
        Assert.Single(result.QualificationShortfalls);
    }

    [Fact]
    public void HasQualificationShortfalls_ConstructedWithoutQualificationShortfalls_IsFalse()
    {
        Assert.False(new CheckResult([]).HasQualificationShortfalls);
        Assert.Empty(new CheckResult([], []).QualificationShortfalls);
    }

    [Fact]
    public void Constructor_NullQualificationShortfalls_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckResult([], [], null!));
    }
}
