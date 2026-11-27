using DutyRoster.Application.ShiftTypes;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.ShiftTypes;

public sealed class ShiftTypeServiceRequirementTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly InMemoryQualificationRepository _qualifications;
    private readonly ShiftTypeService _service;

    public ShiftTypeServiceRequirementTests()
    {
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _qualifications = new InMemoryQualificationRepository(_unitOfWork);
        _qualifications.Seed("Notfall", "Arzt");
        _service = ServiceFactory.CreateShiftTypeService(_shiftTypes, _qualifications, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Guid Doctor => _qualifications.Stored.Single(qualification => qualification.Name == "Arzt").Id;

    private Guid Emergency => _qualifications.Stored.Single(qualification => qualification.Name == "Notfall").Id;

    [Fact]
    public async Task CreateAsync_WithRequirements_ListsRequirementsWithNamesSortedByName()
    {
        var result = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3,
            [new QualificationRequirement(Emergency, 2), new QualificationRequirement(Doctor, 1)],
            Token);

        Assert.True(result.IsSuccess);
        var listed = (await _service.ListAsync(Token)).Single(shiftType => shiftType.Id == result.Value);
        Assert.Equal(
            [new QualificationRequirementDto(Doctor, "Arzt", 1), new QualificationRequirementDto(Emergency, "Notfall", 2)],
            listed.QualificationRequirements);
    }

    [Fact]
    public async Task CreateAsync_UnknownQualification_ReturnsQualificationNotFoundAndStoresNothing()
    {
        var result = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Guid.NewGuid(), 1)], Token);

        Assert.Equal(ShiftTypeErrors.RequirementQualificationNotFound, result.Error);
        Assert.Single(_shiftTypes.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_MinimumCountAboveRequiredStaff_ReturnsErrorAndStoresNothing()
    {
        var result = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 4)], Token);

        Assert.Equal(ShiftTypeErrors.RequirementExceedsRequiredStaff, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_WithRequirements_GetShowsNewRequirements()
    {
        var shiftType = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _service.UpdateAsync(
            shiftType.Id, "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 2)], Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var loaded = await _service.GetAsync(shiftType.Id, Token);
        Assert.Equal([new QualificationRequirementDto(Doctor, "Arzt", 2)], loaded!.QualificationRequirements);
    }

    [Fact]
    public async Task UpdateAsync_UnknownQualification_ReturnsQualificationNotFoundAndKeepsData()
    {
        var shiftType = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _service.UpdateAsync(
            shiftType.Id, "Spätdienst", Six, Fourteen, 3, [new QualificationRequirement(Guid.NewGuid(), 1)], Token);

        Assert.Equal(ShiftTypeErrors.RequirementQualificationNotFound, result.Error);
        Assert.Equal("Frühdienst", shiftType.Name);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_WithoutRequirements_KeepsRequirements()
    {
        var created = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 2)], Token);

        var result = await _service.UpdateAsync(created.Value, "Frühdienst", Six, Fourteen, 2, Token);

        Assert.True(result.IsSuccess);
        var loaded = await _service.GetAsync(created.Value, Token);
        Assert.Equal([new QualificationRequirementDto(Doctor, "Arzt", 2)], loaded!.QualificationRequirements);
    }

    [Fact]
    public async Task UpdateAsync_RequiredStaffBelowRequirement_ReturnsExceedsRequiredStaff()
    {
        var created = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 3)], Token);

        var result = await _service.UpdateAsync(created.Value, "Frühdienst", Six, Fourteen, 2, Token);

        Assert.Equal(ShiftTypeErrors.RequirementExceedsRequiredStaff, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_OnCallWithRequirements_ReturnsOnCallNotEditable()
    {
        var result = await _service.UpdateAsync(
            ShiftType.OnCallId, "Rufdienst", Six, Fourteen, 1, [new QualificationRequirement(Doctor, 1)], Token);

        Assert.Equal(ShiftTypeErrors.OnCallNotEditable, result.Error);
    }

    [Fact]
    public async Task UpdateAsync_NullRequirementElement_Throws()
    {
        var shiftType = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, 3);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _service.UpdateAsync(shiftType.Id, "Frühdienst", Six, Fourteen, 3, [null!], Token));
    }

    [Fact]
    public async Task ListAsync_RenamedQualification_ShowsNewName()
    {
        var created = await _service.CreateAsync(
            "Frühdienst", Six, Fourteen, 3, [new QualificationRequirement(Doctor, 1)], Token);
        _qualifications.Stored.Single(qualification => qualification.Id == Doctor).Rename("Ärztin/Arzt");

        var listed = (await _service.ListAsync(Token)).Single(shiftType => shiftType.Id == created.Value);

        Assert.Equal("Ärztin/Arzt", Assert.Single(listed.QualificationRequirements).QualificationName);
    }

    [Fact]
    public void Equals_SameValuesWithDifferentRequirementListInstances_IsTrue()
    {
        var first = new ShiftTypeDto(
            Guid.Empty, "Frühdienst", ShiftKind.Work, Six, Fourteen, TimeSpan.FromHours(8), false, 3,
            [new QualificationRequirementDto(Guid.Empty, "Arzt", 1)]);
        var second = first with { QualificationRequirements = [new QualificationRequirementDto(Guid.Empty, "Arzt", 1)] };

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_DifferentRequirements_IsFalse()
    {
        var first = new ShiftTypeDto(
            Guid.Empty, "Frühdienst", ShiftKind.Work, Six, Fourteen, TimeSpan.FromHours(8), false, 3,
            [new QualificationRequirementDto(Guid.Empty, "Arzt", 1)]);
        var second = first with { QualificationRequirements = [new QualificationRequirementDto(Guid.Empty, "Arzt", 2)] };

        Assert.NotEqual(first, second);
        Assert.False(first.Equals(null));
    }
}
