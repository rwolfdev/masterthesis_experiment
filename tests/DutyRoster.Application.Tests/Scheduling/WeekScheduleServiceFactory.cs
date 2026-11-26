using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Scheduling;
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
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        params IScheduleRule[] rules) =>
        new(
            assignments,
            employees,
            shiftTypes,
            absences,
            unitOfWork,
            timeProvider,
            CreateWeekCheck(assignments, shiftTypes, absences, rules));

    public static WeekCheckService CreateWeekCheck(
        IAssignmentRepository assignments,
        IShiftTypeRepository shiftTypes,
        IAbsenceRepository absences,
        params IScheduleRule[] rules) =>
        new(assignments, shiftTypes, absences, new ScheduleChecker(rules, DefaultParameters));
}
