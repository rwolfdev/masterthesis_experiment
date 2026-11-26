using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Web.Display;

namespace DutyRoster.Web.Tests.Display;

public sealed class SchedulingErrorTextsTests
{
    public static TheoryData<DomainError> SchedulingErrorCodes =>
    [
        AssignmentErrors.NotFound,
        AssignmentErrors.WorkShiftRequired,
        IsoWeekErrors.Invalid,
    ];

    [Theory]
    [MemberData(nameof(SchedulingErrorCodes))]
    public void For_SchedulingError_ReturnsSpecificGermanText(DomainError error)
    {
        var text = ErrorTexts.For(error);

        Assert.NotEqual(ErrorTexts.For(new DomainError("Unknown.Code")), text);
        Assert.DoesNotContain(error.Code, text, StringComparison.Ordinal);
    }
}
