using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceShortfallTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Tuesday = new(2026, 11, 24);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly WeekScheduleService _service;

    public WeekScheduleServiceShortfallTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _service = WeekScheduleServiceFactory.Create(
            _assignments,
            _employees,
            _shiftTypes,
            new InMemoryAbsenceRepository(_unitOfWork),
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)));
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeekAsync_UnderstaffedCell_ReturnsShortfallWithActualAndRequired()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 3);
        _assignments.Seed(_employees.Seed("Anna Berger").Id, early.Id, Monday);
        _assignments.Seed(_employees.Seed("Paul Otto").Id, early.Id, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        var row = Assert.Single(week.ShiftRows);
        Assert.Equal(new ShortfallDto(2, 3), row.Cells.Single(cell => cell.Date == Monday).Shortfall);
        Assert.Equal(new ShortfallDto(0, 3), row.Cells.Single(cell => cell.Date == Tuesday).Shortfall);
    }

    [Fact]
    public async Task GetWeekAsync_FullyStaffedCell_ReturnsNoShortfall()
    {
        var early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _assignments.Seed(_employees.Seed("Anna Berger").Id, early.Id, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Null(Assert.Single(week.ShiftRows).Cells.Single(cell => cell.Date == Monday).Shortfall);
    }
}
