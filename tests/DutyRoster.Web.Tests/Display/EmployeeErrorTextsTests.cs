using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class EmployeeErrorTextsTests
{
    public static TheoryData<DomainError> EmployeeErrorCodes =>
    [
        EmployeeErrors.NameRequired,
        EmployeeErrors.NotFound,
        EmployeeErrors.QualificationNotFound,
    ];

    [Theory]
    [MemberData(nameof(EmployeeErrorCodes))]
    public void For_EmployeeError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }
}
