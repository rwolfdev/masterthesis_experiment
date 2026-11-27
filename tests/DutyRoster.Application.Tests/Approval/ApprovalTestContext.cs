using DutyRoster.Application.Absences;
using DutyRoster.Application.Approval;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.ShiftTypes;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Application.Tests.Scheduling;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Approval;

/// <summary>
/// All services wired with in-memory repositories and the real rules, for approval scenarios.
/// </summary>
internal sealed class ApprovalTestContext
{
    public ApprovalTestContext()
    {
        Assignments = new InMemoryAssignmentRepository(UnitOfWork);
        Employees = new InMemoryEmployeeRepository(UnitOfWork);
        ShiftTypes = new InMemoryShiftTypeRepository(UnitOfWork);
        Absences = new InMemoryAbsenceRepository(UnitOfWork);
        WeekPlans = new InMemoryWeekPlanRepository(UnitOfWork);

        IScheduleRule[] rules =
        [
            new DoubleBookingRule(),
            new MinimumRestRule(),
            new MaximumDailyWorkingTimeRule(),
            new AbsenceRule(),
            new OnCallCoverageRule(),
        ];
        var weekCheck = WeekScheduleServiceFactory.CreateWeekCheck(Assignments, Employees, ShiftTypes, Absences, rules);
        var revalidator = new ApprovalRevalidator(WeekPlans, weekCheck, UnitOfWork);

        Approval = new ApprovalService(WeekPlans, weekCheck, UnitOfWork);
        Schedule = WeekScheduleServiceFactory.Create(
            Assignments,
            Employees,
            ShiftTypes,
            Absences,
            WeekPlans,
            UnitOfWork,
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 26, 10, 0, 0, TimeSpan.Zero)),
            rules);
        AbsenceService = new AbsenceService(Absences, Employees, revalidator);
        ShiftTypeService = new ShiftTypeService(ShiftTypes, new InMemoryQualificationRepository(UnitOfWork), UnitOfWork, revalidator);
    }

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public InMemoryAssignmentRepository Assignments { get; }

    public InMemoryEmployeeRepository Employees { get; }

    public InMemoryShiftTypeRepository ShiftTypes { get; }

    public InMemoryAbsenceRepository Absences { get; }

    public InMemoryWeekPlanRepository WeekPlans { get; }

    public ApprovalService Approval { get; }

    public WeekScheduleService Schedule { get; }

    public AbsenceService AbsenceService { get; }

    public ShiftTypeService ShiftTypeService { get; }

    /// <summary>
    /// Assigns the employee to the on-call duty on every day of the week, so the week has no on-call gap.
    /// </summary>
    public void CoverOnCall(IsoWeek week, Guid employeeId)
    {
        foreach (var day in week.Days)
        {
            Assignments.Seed(employeeId, ShiftType.OnCallId, day);
        }
    }

    public async Task<bool> IsApprovedAsync(IsoWeek week) =>
        (await WeekPlans.GetByWeekAsync(week, TestContext.Current.CancellationToken))?.IsApproved ?? false;
}
