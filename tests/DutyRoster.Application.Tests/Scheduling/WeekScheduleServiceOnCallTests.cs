using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceOnCallTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Wednesday = new(2026, 11, 25);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly InMemoryAbsenceRepository _absences;
    private readonly WeekScheduleService _service;

    public WeekScheduleServiceOnCallTests()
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
    public async Task GetWeekAsync_NoOnCallAssignments_ReturnsEmptyOnCallDayForEachDay()
    {
        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(Week48.Days, schedule.OnCallDays.Select(day => day.Date));
        Assert.All(schedule.OnCallDays, day => Assert.Empty(day.Assignments));
    }

    [Fact]
    public async Task AssignOnCallAsync_Employee_ShownAsOnCallOfThatDay()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _unitOfWork.SaveCount);
        var schedule = await _service.GetWeekAsync(Week48, Token);
        var onCall = Assert.Single(schedule.OnCallDays.Single(day => day.Date == Wednesday).Assignments);
        Assert.Equal(new AssignmentDto(result.Value, employee.Id, "Anna Berger"), onCall);
        Assert.All(schedule.OnCallDays.Where(day => day.Date != Wednesday), day => Assert.Empty(day.Assignments));
        Assert.Equal(ShiftType.OnCallId, Assert.Single(_assignments.Stored).ShiftTypeId);
    }

    [Fact]
    public async Task AssignOnCallAsync_EmployeeWithWorkShiftSameDay_StoresBothAssignments()
    {
        var employee = _employees.Seed("Anna Berger");
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        await _service.AssignAsync(employee.Id, early.Id, Wednesday, Token);

        var result = await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        Assert.True(result.IsSuccess);
        var schedule = await _service.GetWeekAsync(Week48, Token);
        Assert.Single(schedule.OnCallDays.Single(day => day.Date == Wednesday).Assignments);
        Assert.Single(Assert.Single(schedule.ShiftRows).Cells.Single(cell => cell.Date == Wednesday).Assignments);
    }

    [Fact]
    public async Task AssignOnCallAsync_EmployeeWithoutQualifications_Succeeds()
    {
        var employee = _employees.Seed("Anna Berger");

        var result = await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task AssignOnCallAsync_SecondEmployeeSameDay_StoresBothSortedByName()
    {
        var paul = _employees.Seed("Paul Otto");
        var anna = _employees.Seed("Anna Berger");
        await _service.AssignOnCallAsync(paul.Id, Wednesday, Token);

        var result = await _service.AssignOnCallAsync(anna.Id, Wednesday, Token);

        Assert.True(result.IsSuccess);
        var day = (await _service.GetWeekAsync(Week48, Token)).OnCallDays.Single(onCallDay => onCallDay.Date == Wednesday);
        Assert.Equal(["Anna Berger", "Paul Otto"], day.Assignments.Select(assignment => assignment.EmployeeName));
    }

    [Fact]
    public async Task AssignOnCallAsync_SameEmployeeTwiceSameDay_StoresBoth()
    {
        var employee = _employees.Seed("Anna Berger");
        await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        var result = await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, _assignments.Stored.Count);
    }

    [Fact]
    public async Task AssignOnCallAsync_UnknownEmployee_ReturnsEmployeeNotFoundAndStoresNothing()
    {
        var result = await _service.AssignOnCallAsync(Guid.NewGuid(), Wednesday, Token);

        Assert.Equal(EmployeeErrors.NotFound, result.Error);
        Assert.Empty(_assignments.Stored);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task GetWeekAsync_OnCallAssignment_IsNotShownInWorkShiftRows()
    {
        var employee = _employees.Seed("Anna Berger");
        _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.All(Assert.Single(schedule.ShiftRows).Cells, cell => Assert.Empty(cell.Assignments));
    }

    [Fact]
    public async Task GetWeekAsync_OnCallOfOtherWeek_IsNotShown()
    {
        var employee = _employees.Seed("Anna Berger");
        await _service.AssignOnCallAsync(employee.Id, Week48.Monday.AddDays(-1), Token);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.All(schedule.OnCallDays, day => Assert.Empty(day.Assignments));
    }

    [Fact]
    public async Task RemoveAsync_OnCallAssignment_IsNoLongerShown()
    {
        var employee = _employees.Seed("Anna Berger");
        var assigned = await _service.AssignOnCallAsync(employee.Id, Wednesday, Token);

        var result = await _service.RemoveAsync(assigned.Value, Token);

        Assert.True(result.IsSuccess);
        var schedule = await _service.GetWeekAsync(Week48, Token);
        Assert.All(schedule.OnCallDays, day => Assert.Empty(day.Assignments));
    }
}
