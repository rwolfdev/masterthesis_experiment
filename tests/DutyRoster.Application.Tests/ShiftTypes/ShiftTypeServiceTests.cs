using DutyRoster.Application.ShiftTypes;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.ShiftTypes;

public sealed class ShiftTypeServiceTests
{
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);
    private static readonly TimeOnly TwentyTwo = new(22, 0);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryShiftTypeRepository _repository;
    private readonly ShiftTypeService _service;

    public ShiftTypeServiceTests()
    {
        _repository = new InMemoryShiftTypeRepository(_unitOfWork);
        _service = ServiceFactory.CreateShiftTypeService(_repository, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ListAsync_NoWorkShifts_ContainsOnlyOnCallDuty()
    {
        var onCall = Assert.Single(await _service.ListAsync(Token));

        Assert.Equal(ShiftType.OnCallId, onCall.Id);
        Assert.True(onCall.IsOnCall);
        Assert.Null(onCall.Start);
        Assert.Null(onCall.End);
        Assert.Null(onCall.RequiredStaff);
    }

    [Fact]
    public async Task CreateAsync_ValidValues_ListsShiftTypeWithTimesDurationAndStaff()
    {
        var result = await _service.CreateAsync("Frühdienst", Six, Fourteen, 3, Token);

        Assert.True(result.IsSuccess);
        var listed = (await _service.ListAsync(Token)).Single(shiftType => shiftType.Id == result.Value);
        Assert.Equal(
            new ShiftTypeDto(result.Value, "Frühdienst", ShiftKind.Work, Six, Fourteen, TimeSpan.FromHours(8), false, 3, []),
            listed);
        Assert.False(listed.IsOnCall);
    }

    [Fact]
    public async Task CreateAsync_Start2200End0600_StoresShiftCrossingMidnightWithEightHours()
    {
        var result = await _service.CreateAsync("Nachtdienst", TwentyTwo, Six, 1, Token);

        var shiftType = await _service.GetAsync(result.Value, Token);
        Assert.NotNull(shiftType);
        Assert.True(shiftType.CrossesMidnight);
        Assert.Equal(TimeSpan.FromHours(8), shiftType.Duration);
    }

    [Theory]
    [InlineData("Frühdienst")]
    [InlineData(" frühdienst ")]
    [InlineData("rufdienst")]
    public async Task CreateAsync_ExistingName_ReturnsNameNotUniqueAndStoresNothing(string name)
    {
        _repository.SeedWork("Frühdienst", Six, Fourteen, 1);

        var result = await _service.CreateAsync(name, Six, Fourteen, 1, Token);

        Assert.Equal(ShiftTypeErrors.NameNotUnique, result.Error);
        Assert.Equal(2, _repository.Stored.Count);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_InvalidValue_ReturnsValidationErrorAndStoresNothing()
    {
        var result = await _service.CreateAsync("Frühdienst", Six, Six, 1, Token);

        Assert.Equal(ShiftTypeErrors.StartEqualsEnd, result.Error);
        Assert.Single(_repository.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_NewValues_ListShowsChangedData()
    {
        var shiftType = _repository.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _service.UpdateAsync(shiftType.Id, "Nachtdienst", TwentyTwo, Six, 2, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var listed = (await _service.ListAsync(Token)).Single(item => item.Id == shiftType.Id);
        Assert.Equal(
            new ShiftTypeDto(shiftType.Id, "Nachtdienst", ShiftKind.Work, TwentyTwo, Six, TimeSpan.FromHours(8), true, 2, []),
            listed);
    }

    [Fact]
    public async Task UpdateAsync_OwnNameInDifferentCase_Succeeds()
    {
        var shiftType = _repository.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _service.UpdateAsync(shiftType.Id, "FRÜHDIENST", Six, Fourteen, 3, Token);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task UpdateAsync_NameOfOtherShiftType_ReturnsNameNotUniqueAndKeepsData()
    {
        _repository.SeedWork("Frühdienst", Six, Fourteen, 3);
        var shiftType = _repository.SeedWork("Spätdienst", Fourteen, TwentyTwo, 2);

        var result = await _service.UpdateAsync(shiftType.Id, "frühdienst", Fourteen, TwentyTwo, 2, Token);

        Assert.Equal(ShiftTypeErrors.NameNotUnique, result.Error);
        Assert.Equal("Spätdienst", shiftType.Name);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task UpdateAsync_InvalidRequiredStaff_ReturnsErrorAndKeepsData(int? requiredStaff)
    {
        var shiftType = _repository.SeedWork("Frühdienst", Six, Fourteen, 3);

        var result = await _service.UpdateAsync(shiftType.Id, "Frühdienst", Six, Fourteen, requiredStaff, Token);

        Assert.Equal(ShiftTypeErrors.RequiredStaffInvalid, result.Error);
        Assert.Equal(3, shiftType.RequiredStaff);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_OnCall_ReturnsOnCallNotEditable()
    {
        var result = await _service.UpdateAsync(ShiftType.OnCallId, "Bereitschaft", Six, Fourteen, 1, Token);

        Assert.Equal(ShiftTypeErrors.OnCallNotEditable, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), "Frühdienst", Six, Fourteen, 1, Token);

        Assert.Equal(ShiftTypeErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task ListAsync_SeveralShiftTypes_SortsByNameIgnoringCase()
    {
        _repository.SeedWork("spätdienst", Fourteen, TwentyTwo, 1);
        _repository.SeedWork("Frühdienst", Six, Fourteen, 1);
        _repository.SeedWork("Nachtdienst", TwentyTwo, Six, 1);

        var names = (await _service.ListAsync(Token)).Select(shiftType => shiftType.Name);

        Assert.Equal(["Frühdienst", "Nachtdienst", "Rufdienst", "spätdienst"], names);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _service.GetAsync(Guid.NewGuid(), Token));
    }
}
