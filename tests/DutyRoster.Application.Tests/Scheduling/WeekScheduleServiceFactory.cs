using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Application.Scheduling;
using DutyRoster.Application.Tests.Fakes;
using DutyRoster.Domain.Rules;

namespace DutyRoster.Application.Tests.Scheduling;

/// <summary>
/// Creates the scheduling services for tests, so that new dependencies are wired in one place.
/// </summary>
internal static class WeekScheduleServiceFactory
{
    public static readonly RuleParameters DefaultParameters = new(TimeSpan.FromHours(11), TimeSpan.FromHours(10));

    public static WeekScheduleService Create(
        IAssignmentRepository assignments,
        IEmployeeRepository employees,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        FakeUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        params IScheduleRule[] rules) =>
        Create(assignments, employees, shiftTypes, absences, new InMemoryWeekPlanRepository(unitOfWork), unitOfWork, timeProvider, rules);

    public static WeekScheduleService Create(
        IAssignmentRepository assignments,
        IEmployeeRepository employees,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        IWeekPlanRepository weekPlans,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        params IScheduleRule[] rules) =>
        Create(
            assignments,
            employees,
            new InMemoryQualificationRepository(new FakeUnitOfWork()),
            shiftTypes,
            absences,
            weekPlans,
            unitOfWork,
            timeProvider,
            rules);

    public static WeekScheduleService Create(
        IAssignmentRepository assignments,
        IEmployeeRepository employees,
        IQualificationRepository qualifications,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        IWeekPlanRepository weekPlans,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        params IScheduleRule[] rules)
    {
        var weekCheck = CreateWeekCheck(assignments, employees, shiftTypes, absences, rules);
        return new(
            assignments,
            employees,
            qualifications,
            shiftTypes,
            absences,
            weekPlans,
            timeProvider,
            weekCheck,
            new ApprovalRevalidator(weekPlans, weekCheck, unitOfWork));
    }

    public static WeekCheckService CreateWeekCheck(
        IAssignmentRepository assignments,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        params IScheduleRule[] rules) =>
        CreateWeekCheck(assignments, new InMemoryEmployeeRepository(new FakeUnitOfWork()), shiftTypes, absences, rules);

    public static WeekCheckService CreateWeekCheck(
        IAssignmentRepository assignments,
        IEmployeeRepository employees,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        params IScheduleRule[] rules) =>
        new(assignments, employees, shiftTypes, absences, new ScheduleChecker(rules, DefaultParameters));
}
