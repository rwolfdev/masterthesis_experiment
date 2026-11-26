using DutyRoster.Application.Absences;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Scheduling;

/// <summary>
/// Tests that changes to absences take effect on the check result of existing assignments (US-13 AK 3).
/// </summary>
public sealed class WeekCheckServiceAbsenceTests
{
    private static readonly IsoWeek Week48 = IsoWeek.Create(2026, 48).Value;
    private static readonly DateOnly Tuesday = new(2026, 11, 24);
    private static readonly DateOnly Wednesday = new(2026, 11, 25);
    private static readonly DateOnly Thursday = new(2026, 11, 26);

    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly InMemoryAssignmentRepository _assignments;
    private readonly InMemoryEmployeeRepository _employees;
    private readonly InMemoryAbsenceRepository _absences;
    private readonly AbsenceService _absenceService;
    private readonly WeekCheckService _weekCheck;
    private readonly Guid _employeeId;
    private readonly Assignment _assignment;

    public WeekCheckServiceAbsenceTests()
    {
        _assignments = new InMemoryAssignmentRepository(_unitOfWork);
        _employees = new InMemoryEmployeeRepository(_unitOfWork);
        _absences = new InMemoryAbsenceRepository(_unitOfWork);
        var shiftTypes = new InMemoryShiftTypeRepository(_unitOfWork);
        _absenceService = ServiceFactory.CreateAbsenceService(_absences, _employees, _unitOfWork);
        _weekCheck = WeekScheduleServiceFactory.CreateWeekCheck(_assignments, shiftTypes, _absences, new AbsenceRule());
        var early = shiftTypes.SeedWork("Frühdienst", new TimeOnly(6, 0), new TimeOnly(14, 0), 1);
        _employeeId = _employees.Seed("Anna Berger").Id;
        _assignment = _assignments.Seed(_employeeId, early.Id, Wednesday);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CheckWeekAsync_AbsenceCreatedAfterAssignment_MarksAssignment()
    {
        await _absenceService.CreateAsync(_employeeId, Tuesday, Thursday, AbsenceKind.Sickness, Token);

        var result = await _weekCheck.CheckWeekAsync(Week48, Token);

        var violation = Assert.Single(result.Violations);
        Assert.Equal(RuleKind.AssignmentDuringAbsence, violation.Rule);
        Assert.Equal([_assignment.Id], violation.AssignmentIds);
    }

    [Fact]
    public async Task CheckWeekAsync_AbsenceChangedToCoverAssignment_MarksAssignment()
    {
        var absence = _absences.Seed(_employeeId, Tuesday, Tuesday, AbsenceKind.Vacation);

        await _absenceService.UpdateAsync(_employeeId, absence.Id, Tuesday, Wednesday, AbsenceKind.Vacation, Token);

        Assert.Single((await _weekCheck.CheckWeekAsync(Week48, Token)).Violations);
    }

    [Fact]
    public async Task CheckWeekAsync_AbsenceShortenedBeforeAssignment_RemovesMark()
    {
        var absence = _absences.Seed(_employeeId, Tuesday, Thursday, AbsenceKind.Vacation);

        await _absenceService.UpdateAsync(_employeeId, absence.Id, Tuesday, Tuesday, AbsenceKind.Vacation, Token);

        Assert.Empty((await _weekCheck.CheckWeekAsync(Week48, Token)).Violations);
    }

    [Fact]
    public async Task CheckWeekAsync_AbsenceDeleted_RemovesMark()
    {
        var absence = _absences.Seed(_employeeId, Tuesday, Thursday, AbsenceKind.Vacation);

        await _absenceService.DeleteAsync(_employeeId, absence.Id, Token);

        Assert.Empty((await _weekCheck.CheckWeekAsync(Week48, Token)).Violations);
    }
}
