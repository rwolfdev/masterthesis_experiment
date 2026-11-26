using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.Rules;

/// <summary>
/// The data a rule evaluates: the checked week, the shifts of that week and of the previous and next week (K-6),
/// the absences and the project parameters.
/// </summary>
public sealed class ScheduleContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ScheduleContext"/> class.
    /// </summary>
    /// <param name="week">The checked week.</param>
    /// <param name="shifts">The shifts of the checked week and of the previous and next week.</param>
    /// <param name="absences">The absences that cover days of these weeks.</param>
    /// <param name="parameters">The project parameters.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public ScheduleContext(
        IsoWeek week,
        IEnumerable<ScheduledShift> shifts,
        IEnumerable<Absence> absences,
        RuleParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(week);
        ArgumentNullException.ThrowIfNull(shifts);
        ArgumentNullException.ThrowIfNull(absences);
        ArgumentNullException.ThrowIfNull(parameters);

        Week = week;
        Shifts = shifts.ToList();
        Absences = absences.ToList();
        Parameters = parameters;
    }

    /// <summary>
    /// Gets the checked week.
    /// </summary>
    public IsoWeek Week { get; }

    /// <summary>
    /// Gets the shifts of the checked week and of the previous and next week.
    /// </summary>
    public IReadOnlyList<ScheduledShift> Shifts { get; }

    /// <summary>
    /// Gets the absences that cover days of these weeks.
    /// </summary>
    public IReadOnlyList<Absence> Absences { get; }

    /// <summary>
    /// Gets the project parameters.
    /// </summary>
    public RuleParameters Parameters { get; }

    /// <summary>
    /// Gets the work shifts, the only shifts considered by rules 1 to 3 (A-3).
    /// </summary>
    public IEnumerable<ScheduledShift> WorkShifts => Shifts.Where(shift => shift.IsWork);
}
