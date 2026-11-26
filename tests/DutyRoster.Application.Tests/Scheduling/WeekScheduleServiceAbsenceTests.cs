using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceAbsenceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Sunday = new(2026, 11, 29);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryAbsenceRepository _absences;
    private readonly WeekScheduleService _service;

    public WeekScheduleServiceAbsenceTests()
    {
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _absences = new InMemoryAbsenceRepository(_unitOfWork);
        _service = WeekScheduleServiceFactory.Create(
            new InMemoryAssignmentRepository(_unitOfWork),
            _employees,
            new InMemoryShiftTypeRepository(_unitOfWork),
            _absences,
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeekAsync_NoAbsences_ReturnsEmptyAbsenceDayForEachDay()
    {
        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(Week48.Days, schedule.AbsenceDays.Select(day => day.Date));
        Assert.All(schedule.AbsenceDays, day => Assert.Empty(day.Employees));
    }

    [Fact]
    public async Task GetWeekAsync_AbsenceWithinWeek_MarksEmployeeOnCoveredDaysIncludingBounds()
    {
        var employee = _employees.Seed("Anna Berger");
        _absences.Seed(employee.Id, Monday.AddDays(1), Monday.AddDays(3), AbsenceKind.Vacation);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        var markedDays = schedule.AbsenceDays.Where(day => day.Employees.Count > 0).Select(day => day.Date);
        Assert.Equal([Monday.AddDays(1), Monday.AddDays(2), Monday.AddDays(3)], markedDays);
        Assert.Equal(
            new AbsentEmployeeDto(employee.Id, "Anna Berger", AbsenceKind.Vacation),
            Assert.Single(schedule.AbsenceDays[1].Employees));
    }

    [Fact]
    public async Task GetWeekAsync_AbsenceAcrossWeekBoundaries_MarksOnlyDaysOfShownWeek()
    {
        var employee = _employees.Seed("Anna Berger");
        _absences.Seed(employee.Id, Sunday.AddDays(-1), Sunday.AddDays(5), AbsenceKind.Sickness);

        var thisWeek = await _service.GetWeekAsync(Week48, Token);
        var nextWeek = await _service.GetWeekAsync(Week48.Next, Token);

        Assert.Equal(
            [Sunday.AddDays(-1), Sunday],
            thisWeek.AbsenceDays.Where(day => day.Employees.Count > 0).Select(day => day.Date));
        Assert.Equal(
            Enumerable.Range(1, 5).Select(offset => Sunday.AddDays(offset)),
            nextWeek.AbsenceDays.Where(day => day.Employees.Count > 0).Select(day => day.Date));
    }

    [Fact]
    public async Task GetWeekAsync_AbsenceOutsideWeek_MarksNothing()
    {
        var employee = _employees.Seed("Anna Berger");
        _absences.Seed(employee.Id, Monday.AddDays(-7), Monday.AddDays(-1), AbsenceKind.Vacation);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.All(schedule.AbsenceDays, day => Assert.Empty(day.Employees));
    }

    [Fact]
    public async Task GetWeekAsync_SeveralAbsentEmployees_SortsByName()
    {
        var paul = _employees.Seed("Paul Otto");
        var anna = _employees.Seed("Anna Berger");
        _absences.Seed(paul.Id, Monday, Monday, AbsenceKind.Other);
        _absences.Seed(anna.Id, Monday, Monday, AbsenceKind.Sickness);

        var schedule = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Anna Berger", "Paul Otto"], schedule.AbsenceDays[0].Employees.Select(absent => absent.EmployeeName));
    }
}
