using DutyRoster.Application.Qualifications;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Application.Tests.Qualifications;

public sealed class QualificationServiceTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryQualificationRepository _repository;
    private readonly QualificationService _service;

    public QualificationServiceTests()
    {
        _repository = new InMemoryQualificationRepository(_unitOfWork);
        _service = new QualificationService(_repository, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_ValidName_StoresQualificationAndListsIt()
    {
        var result = await _service.CreateAsync("Erste Hilfe", Token);

        Assert.True(result.IsSuccess);
        var listed = Assert.Single(await _service.ListAsync(Token));
        Assert.Equal(new QualificationDto(result.Value, "Erste Hilfe"), listed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateAsync_MissingName_ReturnsNameRequiredAndStoresNothing(string? name)
    {
        var result = await _service.CreateAsync(name, Token);

        Assert.Equal(QualificationErrors.NameRequired, result.Error);
        Assert.Empty(_repository.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("Erste Hilfe")]
    [InlineData("erste hilfe")]
    [InlineData(" ERSTE HILFE ")]
    public async Task CreateAsync_ExistingName_ReturnsNameNotUniqueAndStoresNothing(string name)
    {
        _repository.Seed("Erste Hilfe");

        var result = await _service.CreateAsync(name, Token);

        Assert.Equal(QualificationErrors.NameNotUnique, result.Error);
        Assert.Single(_repository.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_NewName_ChangesNameInList()
    {
        _repository.Seed("Erste Hilfe");
        var id = _repository.Stored[0].Id;

        var result = await _service.RenameAsync(id, "Ersthelfer", Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(new QualificationDto(id, "Ersthelfer"), Assert.Single(await _service.ListAsync(Token)));
    }

    [Fact]
    public async Task RenameAsync_OwnNameInDifferentCase_Succeeds()
    {
        _repository.Seed("Erste Hilfe");
        var id = _repository.Stored[0].Id;

        var result = await _service.RenameAsync(id, "Erste HILFE", Token);

        Assert.True(result.IsSuccess);
        Assert.Equal("Erste HILFE", (await _service.GetAsync(id, Token))!.Name);
    }

    [Fact]
    public async Task RenameAsync_NameOfOtherQualification_ReturnsNameNotUniqueAndKeepsName()
    {
        _repository.Seed("Erste Hilfe", "Staplerschein");
        var id = _repository.Stored[1].Id;

        var result = await _service.RenameAsync(id, "erste hilfe", Token);

        Assert.Equal(QualificationErrors.NameNotUnique, result.Error);
        Assert.Equal("Staplerschein", (await _service.GetAsync(id, Token))!.Name);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task RenameAsync_MissingName_ReturnsNameRequiredAndStoresNothing(string? name)
    {
        _repository.Seed("Erste Hilfe");
        var id = _repository.Stored[0].Id;

        var result = await _service.RenameAsync(id, name, Token);

        Assert.Equal(QualificationErrors.NameRequired, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RenameAsync_UnknownId_ReturnsNotFound()
    {
        var result = await _service.RenameAsync(Guid.NewGuid(), "Erste Hilfe", Token);

        Assert.Equal(QualificationErrors.NotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ListAsync_SeveralQualifications_SortsByNameIgnoringCase()
    {
        _repository.Seed("Staplerschein", "ärztliche Aufsicht", "Erste Hilfe", "Atemschutz");

        var names = (await _service.ListAsync(Token)).Select(qualification => qualification.Name);

        Assert.Equal(["ärztliche Aufsicht", "Atemschutz", "Erste Hilfe", "Staplerschein"], names);
    }

    [Fact]
    public async Task ListAsync_NoQualifications_ReturnsEmptyList()
    {
        Assert.Empty(await _service.ListAsync(Token));
    }

    [Fact]
    public async Task GetAsync_ExistingId_ReturnsQualification()
    {
        _repository.Seed("Erste Hilfe");
        var id = _repository.Stored[0].Id;

        var qualification = await _service.GetAsync(id, Token);

        Assert.Equal(new QualificationDto(id, "Erste Hilfe"), qualification);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _service.GetAsync(Guid.NewGuid(), Token));
    }
}
