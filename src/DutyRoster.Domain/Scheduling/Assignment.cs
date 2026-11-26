using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Domain.Scheduling;

/// <summary>
/// The assignment of an employee to a shift type on a calendar day: a work shift or the on-call duty.
/// Assignments are independent of the week plan and belong to the week of their day (section 4.3 of the
/// architecture). Multiple and rule-violating assignments are not prevented; rules only report them (A-10).
/// </summary>
public sealed class Assignment
{
    private Assignment(Guid id, Guid employeeId, Guid shiftTypeId, DateOnly date)
    {
        Id = id;
        EmployeeId = employeeId;
        ShiftTypeId = shiftTypeId;
        Date = date;
    }

    /// <summary>
    /// Gets the identifier of the assignment.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the id of the assigned employee.
    /// </summary>
    public Guid EmployeeId { get; }

    /// <summary>
    /// Gets the id of the shift type.
    /// </summary>
    public Guid ShiftTypeId { get; }

    /// <summary>
    /// Gets the calendar day the shift begins on; a shift over midnight belongs to this day (K-2).
    /// </summary>
    public DateOnly Date { get; }

    /// <summary>
    /// Gets the week the assignment belongs to: the week of the day the shift begins on, even if a Sunday shift
    /// ends on the following Monday (K-6).
    /// </summary>
    public IsoWeek Week => IsoWeek.FromDate(Date);

    /// <summary>
    /// Creates a new assignment with a new identifier.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="shiftTypeId">The id of the shift type.</param>
    /// <param name="date">The calendar day the shift begins on.</param>
    /// <returns>The new assignment.</returns>
    /// <exception cref="ArgumentException">An id is empty.</exception>
    public static Assignment Create(Guid employeeId, Guid shiftTypeId, DateOnly date)
    {
        if (employeeId == Guid.Empty)
        {
            throw new ArgumentException("The employee id must not be empty.", nameof(employeeId));
        }

        if (shiftTypeId == Guid.Empty)
        {
            throw new ArgumentException("The shift type id must not be empty.", nameof(shiftTypeId));
        }

        return new Assignment(Guid.CreateVersion7(), employeeId, shiftTypeId, date);
    }

    /// <summary>
    /// Gets the actual period of the assigned work shift, including the part after midnight (K-2).
    /// The current times of the shift type are used, so changes to the shift type take effect (A-9).
    /// </summary>
    /// <param name="shiftType">The shift type of this assignment.</param>
    /// <returns>The period of the shift.</returns>
    /// <exception cref="ArgumentException"><paramref name="shiftType"/> is not the shift type of this assignment.</exception>
    /// <exception cref="InvalidOperationException">The shift type is the on-call duty, which has no period.</exception>
    public TimePeriod GetPeriod(ShiftType shiftType)
    {
        ArgumentNullException.ThrowIfNull(shiftType);
        if (shiftType.Id != ShiftTypeId)
        {
            throw new ArgumentException("The shift type does not belong to this assignment.", nameof(shiftType));
        }

        return shiftType.GetPeriod(Date);
    }
}
