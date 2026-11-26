using DutyRoster.Domain.Rules;

namespace DutyRoster.Domain.Tests.Rules;

public sealed class ViolationTests
{
    private static readonly Guid EmployeeId = Guid.Parse("0193a000-0000-7000-8000-000000000001");
    private static readonly Guid AssignmentId = Guid.Parse("0193a000-0000-7000-8000-0000000000a1");
    private static readonly DateOnly Monday = new(2026, 11, 23);

    [Fact]
    public void Constructor_Values_ReturnsViolationWithValues()
    {
        var violation = new Violation(RuleKind.AssignmentDuringAbsence, Monday, [EmployeeId], [AssignmentId]);

        Assert.Equal(RuleKind.AssignmentDuringAbsence, violation.Rule);
        Assert.Equal(Monday, violation.Date);
        Assert.Equal([EmployeeId], violation.EmployeeIds);
        Assert.Equal([AssignmentId], violation.AssignmentIds);
    }

    [Fact]
    public void Constructor_DuplicateIds_KeepsEachIdOnce()
    {
        var violation = new Violation(RuleKind.DoubleBooking, Monday, [EmployeeId, EmployeeId], [AssignmentId, AssignmentId]);

        Assert.Equal([EmployeeId], violation.EmployeeIds);
        Assert.Equal([AssignmentId], violation.AssignmentIds);
    }

    [Fact]
    public void Constructor_OnCallGapWithoutEmployees_HasNoEmployees()
    {
        var violation = new Violation(RuleKind.OnCallCoverage, Monday, [], []);

        Assert.Empty(violation.EmployeeIds);
    }

    [Fact]
    public void Constructor_NullEmployeeIds_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Violation(RuleKind.OnCallCoverage, Monday, null!, []));
    }

    [Fact]
    public void Constructor_NullAssignmentIds_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Violation(RuleKind.OnCallCoverage, Monday, [], null!));
    }
}
