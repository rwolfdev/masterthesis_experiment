using DutyRoster.Application.Employees;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Employees;

namespace DutyRoster.Application.Tests.Employees;

public sealed class EmployeeServiceTests
{
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryQualificationRepository _qualifications;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly EmployeeService _service;

    public EmployeeServiceTests()
    {
        _qualifications = new InMemoryQualificationRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _service = ServiceFactory.CreateEmployeeService(_employees, _qualifications, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_NameWithQualifications_ListsEmployeeWithQualificationNames()
    {
        var (firstAid, forklift) = SeedTwoQualifications();

        var result = await _service.CreateAsync("Anna Berger", [forklift, firstAid], Token);

        Assert.True(result.IsSuccess);
        var listed = Assert.Single(await _service.ListAsync(Token));
        Assert.Equal(result.Value, listed.Id);
        Assert.Equal("Anna Berger", listed.Name);
        Assert.Equal(["Erste Hilfe", "Staplerschein"], listed.Qualifications.Select(qualification => qualification.Name));
    }

    [Fact]
    public async Task CreateAsync_NoQualifications_ListsEmployeeWithoutQualifications()
    {
        var result = await _service.CreateAsync("Anna Berger", [], Token);

        Assert.True(result.IsSuccess);
        Assert.Empty(Assert.Single(await _service.ListAsync(Token)).Qualifications);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateAsync_MissingName_ReturnsNameRequiredAndStoresNothing(string? name)
    {
        var result = await _service.CreateAsync(name, [], Token);

        Assert.Equal(EmployeeErrors.NameRequired, result.Error);
        Assert.Empty(_employees.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_UnknownQualification_ReturnsQualificationNotFoundAndStoresNothing()
    {
        var result = await _service.CreateAsync("Anna Berger", [Guid.NewGuid()], Token);

        Assert.Equal(EmployeeErrors.QualificationNotFound, result.Error);
        Assert.Empty(_employees.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_SameNameTwice_StoresBothEmployees()
    {
        await _service.CreateAsync("Anna Berger", [], Token);

        var result = await _service.CreateAsync("Anna Berger", [], Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, (await _service.ListAsync(Token)).Count);
    }

    [Fact]
    public async Task UpdateAsync_NewNameAndQualifications_ListShowsChangedData()
    {
        var (firstAid, forklift) = SeedTwoQualifications();
        var employee = _employees.Seed("Anna Berger", firstAid);

        var result = await _service.UpdateAsync(employee.Id, "Anna Schulz", [forklift], Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var listed = Assert.Single(await _service.ListAsync(Token));
        Assert.Equal("Anna Schulz", listed.Name);
        Assert.Equal(["Staplerschein"], listed.Qualifications.Select(qualification => qualification.Name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task UpdateAsync_MissingName_ReturnsNameRequiredAndStoresNothing(string? name)
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.UpdateAsync(employee.Id, name, [], Token);

        Assert.Equal(EmployeeErrors.NameRequired, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal("Anna Berger", employee.Name);
    }

    [Fact]
    public async Task UpdateAsync_UnknownQualification_ReturnsQualificationNotFoundAndKeepsData()
    {
        var (firstAid, _) = SeedTwoQualifications();
        var employee = _employees.Seed("Anna Berger", firstAid);

        var result = await _service.UpdateAsync(employee.Id, "Anna Schulz", [Guid.NewGuid()], Token);

        Assert.Equal(EmployeeErrors.QualificationNotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal("Anna Berger", employee.Name);
        Assert.Equal([firstAid], employee.QualificationIds);
    }

    [Fact]
    public async Task UpdateAsync_UnknownId_ReturnsNotFound()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), "Anna Berger", [], Token);

        Assert.Equal(EmployeeErrors.NotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ListAsync_RenamedQualification_ShowsNewQualificationName()
    {
        var (firstAid, _) = SeedTwoQualifications();
        _employees.Seed("Anna Berger", firstAid);

        _qualifications.Stored.Single(qualification => qualification.Id == firstAid).Rename("Ersthelfer");

        var listed = Assert.Single(await _service.ListAsync(Token));
        Assert.Equal("Ersthelfer", Assert.Single(listed.Qualifications).Name);
    }

    [Fact]
    public async Task ListAsync_SeveralEmployees_SortsByNameIgnoringCase()
    {
        _employees.Seed("Zoe Weber");
        _employees.Seed("Ömer Kaya");
        _employees.Seed("anna Berger");
        _employees.Seed("Paul Otto");

        var names = (await _service.ListAsync(Token)).Select(employee => employee.Name);

        Assert.Equal(["anna Berger", "Ömer Kaya", "Paul Otto", "Zoe Weber"], names);
    }

    [Fact]
    public async Task ListAsync_NoEmployees_ReturnsEmptyList()
    {
        Assert.Empty(await _service.ListAsync(Token));
    }

    [Fact]
    public async Task GetAsync_ExistingId_ReturnsEmployeeWithQualifications()
    {
        var (firstAid, _) = SeedTwoQualifications();
        var employee = _employees.Seed("Anna Berger", firstAid);

        var loaded = await _service.GetAsync(employee.Id, Token);

        Assert.NotNull(loaded);
        Assert.Equal("Anna Berger", loaded.Name);
        Assert.Equal(firstAid, Assert.Single(loaded.Qualifications).Id);
    }

    [Fact]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        Assert.Null(await _service.GetAsync(Guid.NewGuid(), Token));
    }

    private (Guid FirstAid, Guid Forklift) SeedTwoQualifications()
    {
        _qualifications.Seed("Erste Hilfe", "Staplerschein");
        return (_qualifications.Stored[0].Id, _qualifications.Stored[1].Id);
    }
}
