using DutyRoster.Domain.Common;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class ShiftTypeRequirementErrorTextsTests
{
    public static TheoryData<DomainError> RequirementErrorCodes =>
    [
        ShiftTypeErrors.RequirementMinimumCountInvalid,
        ShiftTypeErrors.RequirementExceedsRequiredStaff,
        ShiftTypeErrors.RequirementDuplicate,
        ShiftTypeErrors.RequirementQualificationNotFound,
    ];

    [Theory]
    [MemberData(nameof(RequirementErrorCodes))]
    public void For_RequirementError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }
}
