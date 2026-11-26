using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly InMemoryAbsenceRepository _absences;
    private readonly WeekScheduleService _service;

    public WeekScheduleServiceTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _absences = new InMemoryAbsenceRepository(_unitOfWork);
        _service = WeekScheduleServiceFactory.Create(
            _assignments,
            _employees,
            _shiftTypes,
            _absences,
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void GetCurrentWeek_FixedClock_ReturnsWeekOfToday()
    {
        Assert.Equal(Week48, _service.GetCurrentWeek());
    }

    [Fact]
    public async Task GetWeekAsync_EmptyWeek_ReturnsSevenDaysAndNeighbourWeeks()
    {
        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(Week48, schedule.Week);
        Assert.Equal(Week48.Days, schedule.Days);
        Assert.Equal(IsoWeek.Create(2026, 47).Value, schedule.Previous);
        Assert.Equal(IsoWeek.Create(2026, 49).Value, schedule.Next);
    }

    [Fact]
    public async Task GetWeekAsync_ShiftTypes_ReturnsOneRowPerWorkShiftSortedByStartWithoutOnCall()
    {
        _shiftTypes.SeedWork("Spätdienst", new TimeOnly(14, 0), new TimeOnly(22, 0), 2);
        _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 3);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Frühdienst", "Spätdienst"], schedule.ShiftRows.Select(row => row.Name));
        var early = schedule.ShiftRows[0];
        Assert.Equal(new TimeOnly(6, 0), early.Start);
        Assert.Equal(new TimeOnly(14, 0), early.End);
        Assert.Equal(3, early.RequiredStaff);
        Assert.Equal(Week48.Days, early.Cells.Select(cell => cell.Date));
        Assert.All(early.Cells, cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task GetWeekAsync_Employees_ReturnsEmployeeOptionsSortedByName()
    {
        _employees.Seed("Paul Otto");
        _employees.Seed("Anna Berger");

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Anna Berger", "Paul Otto"], schedule.Employees.Select(employee => employee.Name));
    }

    [Fact]
    public async Task AssignAsync_WorkShift_AssignmentAppearsInCellOfThatDay()
    {
        var employee = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        var wednesday = new DateOnly(2026, 11, 25);

        var result = await _service.AssignAsync(employee.Id, early.Id, wednesday, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var row = Assert.Single((await _service.GetWeekAsync(Week48, Token)).ShiftRows);
        var assigned = Assert.Single(row.Cells.Single(cell => cell.Date == wednesday).Assignments);
        Assert.Equal(new AssignmentDto(result.Value, employee.Id, "Anna Berger"), assigned);
        Assert.All(row.Cells.Where(cell => cell.Date != wednesday), cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task AssignAsync_SameAssignmentTwice_StoresBoth()
    {
        var employee = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);

        await _service.AssignAsync(employee.Id, early.Id, Monday, Token);
        var result = await _service.AssignAsync(employee.Id, early.Id, Monday, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _assignments.Stored.Count);
    }

    [Fact]
    public async Task GetWeekAsync_SundayShiftOverMidnight_ShownOnSundayOfThisWeekOnly()
    {
        var employee = _employees.Seed("Anna Berger");
        var night = _shiftTypes.SeedWork("Nachtdienst", new TimeOnly(22, 0), new TimeOnly(6, 0), 1);
        await _service.AssignAsync(employee.Id, night.Id, Sunday, Token);

        var thisWeek = await _service.GetWeekAsync(Week48, Token);
        var nextWeek = await _service.GetWeekAsync(Week48.Next, Token);

        var row = Assert.Single(thisWeek.ShiftRows);
        Assert.True(row.CrossesMidnight);
        Assert.Single(row.Cells.Single(cell => cell.Date == Sunday).Assignments);
        Assert.All(Assert.Single(nextWeek.ShiftRows).Cells, cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task GetWeekAsync_AssignmentsOfOtherWeeks_AreNotShown()
    {
        var employee = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _assignments.Seed(employee.Id, early.Id, Monday.AddDays(-1));
        _assignments.Seed(employee.Id, early.Id, Sunday.AddDays(1));

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.All(Assert.Single(schedule.ShiftRows).Cells, cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task GetWeekAsync_SeveralAssignmentsInCell_SortsByEmployeeName()
    {
        var paul = _employees.Seed("Paul Otto");
        var anna = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 2);
        _assignments.Seed(paul.Id, early.Id, Monday);
        _assignments.Seed(anna.Id, early.Id, Monday);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        var cell = Assert.Single(schedule.ShiftRows).Cells[0];
        Assert.Equal(["Anna Berger", "Paul Otto"], cell.Assignments.Select(assignment => assignment.EmployeeName));
    }

    [Fact]
    public async Task AssignAsync_UnknownEmployee_ReturnsEmployeeNotFoundAndStoresNothing()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);

        var result = await _service.AssignAsync(Guid.NewGuid(), early.Id, Monday, Token);

        Assert.Equal(EmployeeErrors.NotFound, result.Error);
        Assert.Empty(_assignments.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task AssignAsync_UnknownShiftType_ReturnsShiftTypeNotFoundAndStoresNothing()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.AssignAsync(employee.Id, Guid.NewGuid(), Monday, Token);

        Assert.Equal(ShiftTypeErrors.NotFound, result.Error);
        Assert.Empty(_assignments.Stored);
    }

    [Fact]
    public async Task AssignAsync_OnCall_ReturnsWorkShiftRequiredAndStoresNothing()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.AssignAsync(employee.Id, ShiftType.OnCallId, Monday, Token);

        Assert.Equal(AssignmentErrors.WorkShiftRequired, result.Error);
        Assert.Empty(_assignments.Stored);
    }

    [Fact]
    public async Task RemoveAsync_ExistingAssignment_IsNoLongerShown()
    {
        var employee = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        var assignment = _assignments.Seed(employee.Id, early.Id, Monday);

        var result = await _service.RemoveAsync(assignment.Id, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var schedule = await _service.GetWeekAsync(Week48, Token);
        Assert.All(Assert.Single(schedule.ShiftRows).Cells, cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task RemoveAsync_UnknownAssignment_ReturnsNotFound()
    {
        var result = await _service.RemoveAsync(Guid.NewGuid(), Token);

        Assert.Equal(AssignmentErrors.NotFound, result.Error);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task GetWeekAsync_ShiftTypeChanged_RowShowsNewTimes()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        early.Update("Frühdienst", new TimeOnly(7, 0), new TimeOnly(15, 0), 2);

        var row = Assert.Single((await _service.GetWeekAsync(Week48, Token)).ShiftRows);

        Assert.Equal(new TimeOnly(7, 0), row.Start);
        Assert.Equal(2, row.RequiredStaff);
    }
}
