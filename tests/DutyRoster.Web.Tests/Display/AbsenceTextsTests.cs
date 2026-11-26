using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Common;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class AbsenceTextsTests
{
    public static TheoryData<DomainError> AbsenceErrorCodes =>
    [
        AbsenceErrors.FromRequired,
        AbsenceErrors.ToRequired,
        AbsenceErrors.ToBeforeFrom,
        AbsenceErrors.KindRequired,
        AbsenceErrors.NotFound,
    ];

    [Theory]
    [MemberData(nameof(AbsenceErrorCodes))]
    public void For_AbsenceError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AbsenceKind.Vacation, "Urlaub")]
    [InlineData(AbsenceKind.Sickness, "Krankheit")]
    [InlineData(AbsenceKind.Other, "Sonstiges")]
    public void For_Kind_ReturnsGermanText(AbsenceKind kind, string expected)
    {
        Assert.Equal(expected, AbsenceKindTexts.For(kind));
    }

    [Fact]
    public void All_ContainsEveryDefinedKind()
    {
        Assert.Equal(Enum.GetValues<AbsenceKind>(), AbsenceKindTexts.All.Select(entry => entry.Key));
    }

    [Fact]
    public void For_UndefinedKind_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AbsenceKindTexts.For((AbsenceKind)42));
    }
}
