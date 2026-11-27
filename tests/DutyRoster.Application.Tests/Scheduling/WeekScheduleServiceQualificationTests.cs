using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceQualificationTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Tuesday = new(2026, 11, 24);
    private static readonly TimeOnly Six = new(6, 0);
    private static readonly TimeOnly Fourteen = new(14, 0);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryQualificationRepository _qualifications;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly WeekScheduleService _service;
    private readonly WeekCheckService _weekCheck;

    public WeekScheduleServiceQualificationTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _qualifications = new InMemoryQualificationRepository(_unitOfWork);
        _shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        var absences = new InMemoryAbsenceRepository(_unitOfWork);
        _qualifications.Seed("Notfall", "Arzt");
        _service = WeekScheduleServiceFactory.Create(
            _assignments,
            _employees,
            _qualifications,
            _shiftTypes,
            absences,
            new InMemoryWeekPlanRepository(_unitOfWork),
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)));
        _weekCheck = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, _employees, _shiftTypes, absences);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Guid Doctor => _qualifications.Stored.Single(qualification => qualification.Name == "Arzt").Id;

    private Guid Emergency => _qualifications.Stored.Single(qualification => qualification.Name == "Notfall").Id;

    [Fact]
    public async Task CheckWeekAsync_QualifiedPersonMissing_ReturnsQualificationShortfall()
    {
        var early = SeedEarly(3, new QualificationRequirement(Emergency, 2));
        _assignments.Seed(_employees.Seed("Anna", Emergency).Id, early.Id, Monday);

        var result = await _weekCheck.CheckWeekAsync(Week48, Token);

        var monday = Assert.Single(result.QualificationShortfalls, shortfall => shortfall.Date == Monday);
        Assert.Equal(1, monday.Actual);
        Assert.Equal(2, monday.Required);
        Assert.False(result.HasViolations);
    }

    [Fact]
    public async Task CheckWeekAsync_EmployeeQualificationsChanged_UsesCurrentQualifications()
    {
        var early = SeedEarly(1, new QualificationRequirement(Doctor, 1));
        var lena = _employees.Seed("Lena");
        _assignments.Seed(lena.Id, early.Id, Monday);
        Assert.Contains((await _weekCheck.CheckWeekAsync(Week48, Token)).QualificationShortfalls, shortfall => shortfall.Date == Monday);

        lena.SetQualifications([Doctor]);

        var result = await _weekCheck.CheckWeekAsync(Week48, Token);
        Assert.DoesNotContain(result.QualificationShortfalls, shortfall => shortfall.Date == Monday);
    }

    [Fact]
    public async Task GetWeekAsync_SeveralQualificationsMissing_ReturnsThemBundledInCellSortedByName()
    {
        SeedEarly(3, new QualificationRequirement(Emergency, 2), new QualificationRequirement(Doctor, 1));

        var week = await _service.GetWeekAsync(Week48, Token);

        var cell = Assert.Single(week.ShiftRows).Cells.Single(item => item.Date == Monday);
        Assert.Equal(
            [new QualificationShortfallDto(Doctor, "Arzt", 0, 1), new QualificationShortfallDto(Emergency, "Notfall", 0, 2)],
            cell.QualificationShortfalls);
        Assert.True(week.HasQualificationShortfalls);
        Assert.False(week.HasViolations);
    }

    [Fact]
    public async Task GetWeekAsync_RequirementMetButStaffMissing_ReturnsOnlyStaffShortfall()
    {
        var early = SeedEarly(3, new QualificationRequirement(Doctor, 1));
        _assignments.Seed(_employees.Seed("Paul", Doctor).Id, early.Id, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        var cells = Assert.Single(week.ShiftRows).Cells;
        var monday = cells.Single(item => item.Date == Monday);
        Assert.Empty(monday.QualificationShortfalls);
        Assert.Equal(new ShortfallDto(1, 3), monday.Shortfall);
        Assert.Single(cells.Single(item => item.Date == Tuesday).QualificationShortfalls);
    }

    [Fact]
    public async Task GetWeekAsync_AllRequirementsMet_HasNoQualificationShortfalls()
    {
        SeedEarly(1);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.False(week.HasQualificationShortfalls);
        Assert.All(Assert.Single(week.ShiftRows).Cells, cell => Assert.Empty(cell.QualificationShortfalls));
    }

    [Fact]
    public async Task GetWeekAsync_QualificationsMissingOnSeveralDays_ListsEachNameOnceSortedByName()
    {
        SeedEarly(3, new QualificationRequirement(Emergency, 1), new QualificationRequirement(Doctor, 1));

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Arzt", "Notfall"], week.MissingQualificationNames);
        Assert.True(week.HasBlockingQualificationShortfalls);
        Assert.False(week.CanApprove);
    }

    [Fact]
    public async Task GetWeekAsync_RenamedQualification_ShowsNewName()
    {
        SeedEarly(1, new QualificationRequirement(Doctor, 1));
        _qualifications.Stored.Single(qualification => qualification.Id == Doctor).Rename("Notarzt");

        var week = await _service.GetWeekAsync(Week48, Token);

        var cell = Assert.Single(week.ShiftRows).Cells.Single(item => item.Date == Monday);
        Assert.Equal("Notarzt", Assert.Single(cell.QualificationShortfalls).QualificationName);
    }

    private ShiftType SeedEarly(int requiredStaff, params QualificationRequirement[] requirements)
    {
        var early = _shiftTypes.SeedWork("Frühdienst", Six, Fourteen, requiredStaff);
        early.Update("Frühdienst", Six, Fourteen, requiredStaff, requirements);
        return early;
    }
}
