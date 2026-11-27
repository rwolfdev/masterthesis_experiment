using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Tests.ShiftTypes;

public sealed class ShiftTypeQualificationRequirementTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);
    private static readonly Guid Doctor = Guid.Parse("0193a000-0000-7000-8000-0000000000d1");
    private static readonly Guid Emergency = Guid.Parse("0193a000-0000-7000-8000-0000000000d2");

    [Fact]
    public void CreateWork_WithoutRequirements_HasNoRequirements()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3).Value;

        Assert.Empty(shiftType.QualificationRequirements);
    }

    [Fact]
    public void CreateWork_ValidRequirements_StoresRequirements()
    {
        var result = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1), new QualificationRequirement(Emergency, 3)]);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [new QualificationRequirement(Doctor, 1), new QualificationRequirement(Emergency, 3)],
            result.Value.QualificationRequirements);
    }

    [Fact]
    public void CreateWork_SumOfMinimumCountsExceedsRequiredStaff_Succeeds()
    {
        var result = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 2, [new QualificationRequirement(Doctor, 2), new QualificationRequirement(Emergency, 2)]);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateWork_MinimumCountBelowOne_ReturnsMinimumCountInvalid(int minimumCount)
    {
        var result = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, minimumCount)]);

        Assert.True(result.IsFailure);
        Assert.Equal(ShiftTypeErrors.RequirementMinimumCountInvalid, result.Error);
    }

    [Fact]
    public void CreateWork_MinimumCountAboveRequiredStaff_ReturnsExceedsRequiredStaff()
    {
        var result = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 4)]);

        Assert.Equal(ShiftTypeErrors.RequirementExceedsRequiredStaff, result.Error);
    }

    [Fact]
    public void CreateWork_MinimumCountEqualsRequiredStaff_Succeeds()
    {
        var result = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 3)]);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void CreateWork_SameQualificationTwice_ReturnsDuplicate()
    {
        var result = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1), new QualificationRequirement(Doctor, 2)]);

        Assert.Equal(ShiftTypeErrors.RequirementDuplicate, result.Error);
    }

    [Fact]
    public void CreateWork_InvalidBaseValuesAndInvalidRequirement_ReturnsBaseError()
    {
        var result = ShiftType.CreateWork("Frühdienst", Six, Six, 3, [new QualificationRequirement(Doctor, 0)]);

        Assert.Equal(ShiftTypeErrors.StartEqualsEnd, result.Error);
    }

    [Fact]
    public void CreateWork_NullRequirements_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, null!));
    }

    [Fact]
    public void CreateWork_NullRequirementElement_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [null!]));
    }

    [Fact]
    public void Update_WithRequirements_ReplacesRequirements()
    {
        var shiftType = ShiftType.CreateWork(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1), new QualificationRequirement(Emergency, 1)]).Value;

        var result = shiftType.Update("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Emergency, 2)]);

        Assert.True(result.IsSuccess);
        Assert.Equal([new QualificationRequirement(Emergency, 2)], shiftType.QualificationRequirements);
    }

    [Fact]
    public void Update_EmptyRequirements_RemovesAllRequirements()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1)]).Value;

        shiftType.Update("Frühdienst", Six, Fourteen, 3, []);

        Assert.Empty(shiftType.QualificationRequirements);
    }

    [Fact]
    public void Update_InvalidRequirement_ChangesNothing()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1)]).Value;

        var result = shiftType.Update("Spätdienst", Six, Fourteen, 3, [new QualificationRequirement(Emergency, 5)]);

        Assert.Equal(ShiftTypeErrors.RequirementExceedsRequiredStaff, result.Error);
        Assert.Equal("Frühdienst", shiftType.Name);
        Assert.Equal([new QualificationRequirement(Doctor, 1)], shiftType.QualificationRequirements);
    }

    [Fact]
    public void Update_WithoutRequirements_KeepsRequirements()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 2)]).Value;

        var result = shiftType.Update("Frühdienst", Six, Fourteen, 2);

        Assert.True(result.IsSuccess);
        Assert.Equal([new QualificationRequirement(Doctor, 2)], shiftType.QualificationRequirements);
    }

    [Fact]
    public void Update_RequiredStaffBelowKeptRequirement_ReturnsExceedsRequiredStaffAndChangesNothing()
    {
        var shiftType = ShiftType.CreateWork("Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 3)]).Value;

        var result = shiftType.Update("Frühdienst", Six, Fourteen, 2);

        Assert.Equal(ShiftTypeErrors.RequirementExceedsRequiredStaff, result.Error);
        Assert.Equal(3, shiftType.RequiredStaff);
    }

    [Fact]
    public void Update_OnCallWithRequirements_ReturnsOnCallNotEditable()
    {
        var onCall = ShiftType.CreateOnCall("Rufdienst");

        var result = onCall.Update("Rufdienst", Six, Fourteen, 1, [new QualificationRequirement(Doctor, 1)]);

        Assert.Equal(ShiftTypeErrors.OnCallNotEditable, result.Error);
        Assert.Empty(onCall.QualificationRequirements);
    }

    [Fact]
    public void CreateOnCall_HasNoRequirements()
    {
        Assert.Empty(ShiftType.CreateOnCall("Rufdienst").QualificationRequirements);
    }
}
