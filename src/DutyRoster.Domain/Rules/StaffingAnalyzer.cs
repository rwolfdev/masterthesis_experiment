using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Rules;

/// <summary>
/// Determines the understaffing of a week (US-14). A stateless, pure function without I/O.
/// </summary>
public static class StaffingAnalyzer
{
    /// <summary>
    /// Determines the understaffing for every day of the week and every work shift type, also on days without any
    /// assignment of that type (US-14 AK 2); the required staff applies to each day alike (K-5). The actual number
    /// counts distinct persons, so an employee assigned twice to the same shift counts once (R-12). The on-call duty
    /// and overstaffing are not reported (K-7, K-11).
    /// </summary>
    /// <param name="week">The checked week.</param>
    /// <param name="shiftTypes">The shift types; the on-call duty is ignored.</param>
    /// <param name="shifts">The shifts; shifts outside the week are ignored.</param>
    /// <returns>The understaffing, sorted by day and in the order of <paramref name="shiftTypes"/>.</returns>
    public static IReadOnlyList<StaffingShortfall> Analyze(
        IsoWeek week,
        IEnumerable<ShiftType> shiftTypes,
        IEnumerable<ScheduledShift> shifts)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(shiftTypes);
        ArgumentNullException.ThrowIfNull(shifts);

        var workShiftTypes = shiftTypes.Where(shiftType => !shiftType.IsOnCall).ToList();
        var staffed = shifts
            .Where(shift => shift.IsWork)
            .GroupBy(shift => (shift.Date, shift.ShiftTypeId))
            .ToDictionary(group => group.Key, group => group.Select(shift => shift.EmployeeId).Distinct().Count());

        return week.Days
            .SelectMany(day => workShiftTypes.Select(shiftType => new StaffingShortfall(
                day,
                shiftType.Id,
                staffed.GetValueOrDefault((day, shiftType.Id)),
                shiftType.RequiredStaff!.Value)))
            .Where(shortfall => shortfall.Actual < shortfall.Required)
            .ToList();
    }
}
