using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class ApprovalErrorTextsTests
{
    [Fact]
    public void For_WeekPlanHasViolations_ReturnsSpecificGermanText()
    {
        var text = ErrorTexts.For(WeekPlanErrors.HasViolations);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(WeekPlanErrors.HasViolations.Code, text, StringComparison.Ordinal);
    }
}
