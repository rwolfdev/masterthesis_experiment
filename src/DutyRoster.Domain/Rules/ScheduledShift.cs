using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Rules;

/// <summary>
/// An assignment resolved with its shift type, as the rules need it: for a work shift including the actual
/// period with the part after midnight (K-2).
/// </summary>
public sealed class ScheduledShift
{
    private ScheduledShift(Assignment assignment, ShiftType shiftType)
    {
        AssignmentId = assignment.Id;
        EmployeeId = assignment.EmployeeId;
        ShiftTypeId = assignment.ShiftTypeId;
        Date = assignment.Date;
        Kind = shiftType.Kind;
        Period = shiftType.IsOnCall ? null : assignment.GetPeriod(shiftType);
    }

    /// <summary>
    /// Gets the id of the assignment.
    /// </summary>
    public Guid AssignmentId { get; }

    /// <summary>
    /// Gets the id of the assigned employee.
    /// </summary>
    public Guid EmployeeId { get; }

    /// <summary>
    /// Gets the id of the shift type.
    /// </summary>
    public Guid ShiftTypeId { get; }

    /// <summary>
    /// Gets the calendar day the shift begins on (K-2).
    /// </summary>
    public DateOnly Date { get; }

    /// <summary>
    /// Gets the kind of the shift.
    /// </summary>
    public ShiftKind Kind { get; }

    /// <summary>
    /// Gets a value indicating whether this is a work shift; only work shifts count for rules 1 to 3 (A-3).
    /// </summary>
    public bool IsWork => Kind == ShiftKind.Work;

    /// <summary>
    /// Gets the actual period of a work shift, or <see langword="null"/> for the all-day on-call duty.
    /// </summary>
    public TimePeriod? Period { get; }

    /// <summary>
    /// Resolves an assignment with its shift type, using the current times of the shift type (A-9).
    /// </summary>
    /// <param name="assignment">The assignment.</param>
    /// <param name="shiftType">The shift type of the assignment.</param>
    /// <returns>The resolved shift.</returns>
    /// <exception cref="ArgumentException"><paramref name="shiftType"/> is not the shift type of the assignment.</exception>
    public static ScheduledShift From(Assignment assignment, ShiftType shiftType)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        ArgumentNullException.ThrowIfNull(shiftType);
        if (shiftType.Id != assignment.ShiftTypeId)
        {
            throw new ArgumentException("The shift type does not belong to the assignment.", nameof(shiftType));
        }

        return new ScheduledShift(assignment, shiftType);
    }
}
