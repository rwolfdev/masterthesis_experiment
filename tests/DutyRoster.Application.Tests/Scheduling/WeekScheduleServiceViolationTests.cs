using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Scheduling;

public sealed class WeekScheduleServiceViolationTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Monday = new(2026, 11, 23);
    private static readonly DateOnly Tuesday = new(2026, 11, 24);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryShiftTypeRepository _shiftTypes;
    private readonly WeekScheduleService _service;
    private readonly ShiftType _early;

    public WeekScheduleServiceViolationTests()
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
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)),
            DelegateRule.EveryWorkShift());
        _early = _shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetWeekAsync_NoViolations_ReturnsNoViolations()
    {
        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Empty(week.Violations);
        Assert.False(week.HasViolations);
    }

    [Fact]
    public async Task GetWeekAsync_Violation_ReturnsRuleDayAndEmployeeName()
    {
        var employee = _employees.Seed("Anna Berger");
        var assignment = _assignments.Seed(employee.Id, _early.Id, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        var violation = Assert.Single(week.Violations);
        Assert.Equal(RuleKind.DoubleBooking, violation.Rule);
        Assert.Equal(Monday, violation.Date);
        Assert.Equal(["Anna Berger"], violation.EmployeeNames);
        Assert.Equal([assignment.Id], violation.AssignmentIds);
        Assert.True(week.HasViolations);
    }

    [Fact]
    public async Task GetWeekAsync_EmployeeRenamed_ReturnsNewNameInViolation()
    {
        var employee = _employees.Seed("Anna Berger");
        _assignments.Seed(employee.Id, _early.Id, Monday);
        employee.Rename("Anna Schmidt");

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Anna Schmidt"], Assert.Single(week.Violations).EmployeeNames);
    }

    [Fact]
    public async Task GetWeekAsync_SeveralViolations_ReturnsViolationsSortedByDay()
    {
        var employee = _employees.Seed("Anna Berger");
        _assignments.Seed(employee.Id, _early.Id, Tuesday);
        _assignments.Seed(employee.Id, _early.Id, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal([Monday, Tuesday], week.Violations.Select(violation => violation.Date));
    }

    [Fact]
    public async Task GetWeekAsync_ViolationWithSeveralEmployees_ReturnsNamesSorted()
    {
        var zoe = _employees.Seed("Zoe Wagner");
        var anna = _employees.Seed("Anna Berger");
        var service = WeekScheduleServiceFactory.Create(
            _assignments,
            _employees,
            _shiftTypes,
            new InMemoryAbsenceRepository(_unitOfWork),
            _unitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)),
            new DelegateRule(_ => [new Violation(RuleKind.OnCallCoverage, Monday, [zoe.Id, anna.Id], [])]));

        var week = await service.GetWeekAsync(Week48, Token);

        Assert.Equal(["Anna Berger", "Zoe Wagner"], Assert.Single(week.Violations).EmployeeNames);
    }

    [Fact]
    public async Task IsInViolation_InvolvedAndUninvolvedAssignment_MarksOnlyInvolvedAssignment()
    {
        var employee = _employees.Seed("Anna Berger");
        var work = _assignments.Seed(employee.Id, _early.Id, Monday);
        var onCall = _assignments.Seed(employee.Id, ShiftType.OnCallId, Monday);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.True(week.IsInViolation(work.Id));
        Assert.False(week.IsInViolation(onCall.Id));
    }

    [Fact]
    public async Task GetWeekAsync_AfterRemovingViolatingAssignment_ReturnsCurrentCheckResult()
    {
        var employee = _employees.Seed("Anna Berger");
        var assignment = _assignments.Seed(employee.Id, _early.Id, Monday);
        await _service.RemoveAsync(assignment.Id, Token);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Empty(week.Violations);
    }

    [Fact]
    public async Task GetWeekAsync_AfterAssigning_ReturnsCurrentCheckResult()
    {
        var employee = _employees.Seed("Anna Berger");
        var result = await _service.AssignAsync(employee.Id, _early.Id, Monday, Token);

        var week = await _service.GetWeekAsync(Week48, Token);

        Assert.Equal([result.Value], Assert.Single(week.Violations).AssignmentIds);
    }
}
