using DutyRoster.Domain.Common;
using DutyRoster.Domain.ShiftTypes;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class ShiftTypeErrorTextsTests
{
    public static TheoryData<DomainError> ShiftTypeErrorCodes =>
    [
        ShiftTypeErrors.NameRequired,
        ShiftTypeErrors.NameNotUnique,
        ShiftTypeErrors.StartRequired,
        ShiftTypeErrors.EndRequired,
        ShiftTypeErrors.StartEqualsEnd,
        ShiftTypeErrors.RequiredStaffInvalid,
        ShiftTypeErrors.OnCallNotEditable,
        ShiftTypeErrors.NotFound,
    ];

    [Theory]
    [MemberData(nameof(ShiftTypeErrorCodes))]
    public void For_ShiftTypeError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }
}
