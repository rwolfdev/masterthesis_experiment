using DutyRoster.Application.Absences;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Employees;

namespace DutyRoster.Application.Tests.Absences;

public sealed class AbsenceServiceTests
{
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Friday = new(2026, 11, 27);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAbsenceRepository _absences;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly AbsenceService _service;

    public AbsenceServiceTests()
    {
        _absences = new InMemoryAbsenceRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _service = ServiceFactory.CreateAbsenceService(_absences, _employees, _unitOfWork);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_ValidValues_AbsenceAppearsInListOfEmployee()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.CreateAsync(employee.Id, Monday, Friday, AbsenceKind.Vacation, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var list = await _service.ListForEmployeeAsync(employee.Id, Token);
        Assert.NotNull(list);
        Assert.Equal("Anna Berger", list.EmployeeName);
        Assert.Equal(new AbsenceDto(result.Value, employee.Id, Monday, Friday, AbsenceKind.Vacation), Assert.Single(list.Absences));
    }

    [Fact]
    public async Task CreateAsync_AcrossWeekBoundary_IsStored()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.CreateAsync(employee.Id, Friday, Friday.AddDays(10), AbsenceKind.Sickness, Token);

        Assert.True(result.IsSuccess);
        Assert.Single(_absences.Stored);
    }

    [Fact]
    public async Task CreateAsync_ToBeforeFrom_ReturnsErrorAndStoresNothing()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.CreateAsync(employee.Id, Friday, Monday, AbsenceKind.Vacation, Token);

        Assert.Equal(AbsenceErrors.ToBeforeFrom, result.Error);
        Assert.Empty(_absences.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAsync_MissingKind_ReturnsErrorAndStoresNothing()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.CreateAsync(employee.Id, Monday, Friday, null, Token);

        Assert.Equal(AbsenceErrors.KindRequired, result.Error);
        Assert.Empty(_absences.Stored);
    }

    [Fact]
    public async Task CreateAsync_UnknownEmployee_ReturnsEmployeeNotFound()
    {
        var result = await _service.CreateAsync(Guid.NewGuid(), Monday, Friday, AbsenceKind.Vacation, Token);

        Assert.Equal(EmployeeErrors.NotFound, result.Error);
        Assert.Empty(_absences.Stored);
    }

    [Fact]
    public async Task ListForEmployeeAsync_SeveralAbsences_SortsChronologicallyAndOmitsOtherEmployees()
    {
        var anna = _employees.Seed("Anna Berger");
        var paul = _employees.Seed("Paul Otto");
        _absences.Seed(anna.Id, Friday, Friday, AbsenceKind.Other);
        _absences.Seed(paul.Id, Monday, Monday, AbsenceKind.Vacation);
        _absences.Seed(anna.Id, Monday, Friday, AbsenceKind.Vacation);
        _absences.Seed(anna.Id, Monday, Monday, AbsenceKind.Sickness);

        var list = await _service.ListForEmployeeAsync(anna.Id, Token);

        Assert.Equal(
            [(Monday, Monday), (Monday, Friday), (Friday, Friday)],
            list!.Absences.Select(absence => (absence.From, absence.To)));
    }

    [Fact]
    public async Task ListForEmployeeAsync_UnknownEmployee_ReturnsNull()
    {
        Assert.Null(await _service.ListForEmployeeAsync(Guid.NewGuid(), Token));
    }

    [Fact]
    public async Task UpdateAsync_NewValues_ListShowsChangedAbsence()
    {
        var employee = _employees.Seed("Anna Berger");
        var absence = _absences.Seed(employee.Id, Monday, Friday, AbsenceKind.Vacation);

        var result = await _service.UpdateAsync(employee.Id, absence.Id, Monday, Monday.AddDays(1), AbsenceKind.Sickness, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Equal(
            new AbsenceDto(absence.Id, employee.Id, Monday, Monday.AddDays(1), AbsenceKind.Sickness),
            await _service.GetAsync(employee.Id, absence.Id, Token));
    }

    [Fact]
    public async Task UpdateAsync_InvalidValues_ReturnsErrorAndKeepsAbsence()
    {
        var employee = _employees.Seed("Anna Berger");
        var absence = _absences.Seed(employee.Id, Monday, Friday, AbsenceKind.Vacation);

        var result = await _service.UpdateAsync(employee.Id, absence.Id, Friday, Monday, AbsenceKind.Vacation, Token);

        Assert.Equal(AbsenceErrors.ToBeforeFrom, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
        Assert.Equal(Monday, absence.From);
    }

    [Fact]
    public async Task UpdateAsync_AbsenceOfOtherEmployee_ReturnsNotFoundAndKeepsAbsence()
    {
        var anna = _employees.Seed("Anna Berger");
        var paul = _employees.Seed("Paul Otto");
        var absence = _absences.Seed(anna.Id, Monday, Friday, AbsenceKind.Vacation);

        var result = await _service.UpdateAsync(paul.Id, absence.Id, Monday, Monday, AbsenceKind.Other, Token);

        Assert.Equal(AbsenceErrors.NotFound, result.Error);
        Assert.Equal(Friday, absence.To);
    }

    [Fact]
    public async Task UpdateAsync_UnknownAbsence_ReturnsNotFound()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.UpdateAsync(employee.Id, Guid.NewGuid(), Monday, Friday, AbsenceKind.Vacation, Token);

        Assert.Equal(AbsenceErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task DeleteAsync_ExistingAbsence_IsNoLongerListed()
    {
        var employee = _employees.Seed("Anna Berger");
        var absence = _absences.Seed(employee.Id, Monday, Friday, AbsenceKind.Vacation);

        var result = await _service.DeleteAsync(employee.Id, absence.Id, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        Assert.Empty((await _service.ListForEmployeeAsync(employee.Id, Token))!.Absences);
    }

    [Fact]
    public async Task DeleteAsync_AbsenceOfOtherEmployee_ReturnsNotFoundAndKeepsAbsence()
    {
        var anna = _employees.Seed("Anna Berger");
        var paul = _employees.Seed("Paul Otto");
        var absence = _absences.Seed(anna.Id, Monday, Friday, AbsenceKind.Vacation);

        var result = await _service.DeleteAsync(paul.Id, absence.Id, Token);

        Assert.Equal(AbsenceErrors.NotFound, result.Error);
        Assert.Single(_absences.Stored);
    }

    [Fact]
    public async Task GetAsync_AbsenceOfOtherEmployee_ReturnsNull()
    {
        var anna = _employees.Seed("Anna Berger");
        var absence = _absences.Seed(anna.Id, Monday, Friday, AbsenceKind.Vacation);

        Assert.Null(await _service.GetAsync(Guid.NewGuid(), absence.Id, Token));
    }
}
