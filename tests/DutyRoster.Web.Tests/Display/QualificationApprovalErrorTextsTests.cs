using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class QualificationApprovalErrorTextsTests
{
    [Fact]
    public void For_HasQualificationShortfalls_ReturnsSpecificGermanText()
    {
        var text = ErrorTexts.For(WeekPlanErrors.HasQualificationShortfalls);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.Contains("Qualifikationen fehlen", text, StringComparison.Ordinal);
    }
}
