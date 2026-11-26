using DutyRoster.Domain.Rules;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class RuleTextsTests
{
    [Theory]
    [InlineData(RuleKind.DoubleBooking, "Doppelbelegung")]
    [InlineData(RuleKind.MinimumRest, "Mindestruhezeit")]
    [InlineData(RuleKind.MaximumDailyWorkingTime, "Maximale Tagesarbeitszeit")]
    [InlineData(RuleKind.AssignmentDuringAbsence, "Einsatz während Abwesenheit")]
    [InlineData(RuleKind.OnCallCoverage, "Rufdienstlücke")]
    public void For_Rule_ReturnsGermanText(RuleKind rule, string expected)
    {
        Assert.Equal(expected, RuleTexts.For(rule));
    }

    [Fact]
    public void For_EveryDefinedRule_ReturnsText()
    {
        Assert.All(Enum.GetValues<RuleKind>(), rule => Assert.False(string.IsNullOrWhiteSpace(RuleTexts.For(rule))));
    }

    [Fact]
    public void For_UndefinedRule_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RuleTexts.For((RuleKind)42));
    }
}
