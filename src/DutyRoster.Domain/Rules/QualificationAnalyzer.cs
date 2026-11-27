using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Rules;

/// <summary>
/// Determines the missing qualifications of a week (US-17). A stateless, pure function without I/O (R-16).
/// </summary>
public static class QualificationAnalyzer
{
    /// <summary>
    /// Determines the missing qualifications for every day of the week, every work shift type and each of its
    /// qualification requirements, also on days without any assignment of that type (US-17 AK 2). The actual number
    /// counts distinct assigned persons with the qualification (CR-4); a person counts for each of their
    /// qualifications (CR-3). The on-call duty and fulfilled requirements are not reported (CR-5).
    /// </summary>
    /// <param name="week">The checked week.</param>
    /// <param name="shiftTypes">The shift types; the on-call duty is ignored.</param>
    /// <param name="shifts">The shifts; shifts outside the week are ignored.</param>
    /// <param name="employees">
    /// The employees with their current qualifications; an assigned person who is not contained has no qualification.
    /// </param>
    /// <returns>
    /// The missing qualifications, sorted by day, in the order of <paramref name="shiftTypes"/> and then in the order
    /// of the requirements of each shift type.
    /// </returns>
    public static IReadOnlyList<QualificationShortfall> Analyze(
        IsoWeek week,
        IEnumerable<ShiftType> shiftTypes,
        IEnumerable<ScheduledShift> shifts,
        IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(shiftTypes);
        ArgumentNullException.ThrowIfNull(shifts);
        ArgumentNullException.ThrowIfNull(employees);

        var workShiftTypes = shiftTypes.Where(shiftType => !shiftType.IsOnCall).ToList();
        var qualificationsByEmployee = employees.ToDictionary(employee => employee.Id, employee => employee.QualificationIds);
        var staffed = shifts
            .Where(shift => shift.IsWork)
            .GroupBy(shift => (shift.Date, shift.ShiftTypeId))
            .ToDictionary(group => group.Key, group => group.Select(shift => shift.EmployeeId).Distinct().ToList());

        return week.Days
            .SelectMany(day => workShiftTypes.SelectMany(shiftType =>
            {
                var assigned = staffed.GetValueOrDefault((day, shiftType.Id)) ?? [];
                return shiftType.QualificationRequirements.Select(requirement => new QualificationShortfall(
                    day,
                    shiftType.Id,
                    requirement.QualificationId,
                    assigned.Count(employeeId => HasQualification(qualificationsByEmployee, employeeId, requirement.QualificationId)),
                    requirement.MinimumCount));
            }))
            .Where(shortfall => shortfall.Actual < shortfall.Required)
            .ToList();
    }

    private static bool HasQualification(
        Dictionary<Guid, IReadOnlyCollection<Guid>> qualificationsByEmployee, Guid employeeId, Guid qualificationId) =>
        qualificationsByEmployee.TryGetValue(employeeId, out var qualificationIds) && qualificationIds.Contains(qualificationId);
}
