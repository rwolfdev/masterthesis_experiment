using DutyRoster.Domain.Common;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class ErrorTextsTests
{
    public static TheoryData<DomainError> QualificationErrorCodes =>
    [
        QualificationErrors.NameRequired,
        QualificationErrors.NameNotUnique,
        QualificationErrors.NotFound,
    ];

    [Theory]
    [MemberData(nameof(QualificationErrorCodes))]
    public void For_QualificationError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }

    [Fact]
    public void For_UnknownCode_ReturnsGenericGermanText()
    {
        Assert.Equal("Die Eingabe konnte nicht gespeichert werden.", ErrorTexts.For(new DomainError("Unknown.Code")));
    }
}
