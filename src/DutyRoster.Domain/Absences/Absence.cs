using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Absences;

/// <summary>
/// An all-day absence of an employee from a first to a last day, both included. It may span several days and
/// cross week boundaries; it can be changed and deleted (K-8).
/// </summary>
public sealed class Absence
{
    private Absence(Guid id, Guid employeeId, DateOnly from, DateOnly to, AbsenceKind kind)
    {
        Id = id;
        EmployeeId = employeeId;
        From = from;
        To = to;
        Kind = kind;
    }

    /// <summary>
    /// Gets the identifier of the absence.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the id of the absent employee.
    /// </summary>
    public Guid EmployeeId { get; }

    /// <summary>
    /// Gets the first day of the absence.
    /// </summary>
    public DateOnly From { get; private set; }

    /// <summary>
    /// Gets the last day of the absence; it belongs to the absence.
    /// </summary>
    public DateOnly To { get; private set; }

    /// <summary>
    /// Gets the kind of the absence.
    /// </summary>
    public AbsenceKind Kind { get; private set; }

    /// <summary>
    /// Creates a new absence with a new identifier.
    /// </summary>
    /// <param name="employeeId">The id of the employee.</param>
    /// <param name="from">The first day.</param>
    /// <param name="to">The last day; it must not lie before <paramref name="from"/>.</param>
    /// <param name="kind">The kind of the absence.</param>
    /// <returns>The new absence, or the first validation error of <see cref="AbsenceErrors"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="employeeId"/> is empty.</exception>
    public static Result<Absence> Create(Guid employeeId, DateOnly? from, DateOnly? to, AbsenceKind? kind)
    {
        if (employeeId == Guid.Empty)
        {
            throw new ArgumentException("The employee id must not be empty.", nameof(employeeId));
        }

        var error = Validate(from, to, kind);
        if (error is not null)
        {
            return Result.Failure<Absence>(error);
        }

        return Result.Success(new Absence(Guid.CreateVersion7(), employeeId, from!.Value, to!.Value, kind!.Value));
    }

    /// <summary>
    /// Changes period and kind of the absence. Nothing is changed if a value is invalid.
    /// </summary>
    /// <param name="from">The new first day.</param>
    /// <param name="to">The new last day.</param>
    /// <param name="kind">The new kind.</param>
    /// <returns>Success, or the first validation error of <see cref="AbsenceErrors"/>.</returns>
    public Result Update(DateOnly? from, DateOnly? to, AbsenceKind? kind)
    {
        var error = Validate(from, to, kind);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        From = from!.Value;
        To = to!.Value;
        Kind = kind!.Value;
        return Result.Success();
    }

    /// <summary>
    /// Determines whether the absence covers a day; the first and the last day are included (US-13 AK 5).
    /// </summary>
    /// <param name="date">The day.</param>
    /// <returns><see langword="true"/> if the employee is absent on that day; otherwise <see langword="false"/>.</returns>
    public bool Covers(DateOnly date) => date >= From && date <= To;

    /// <summary>
    /// Determines whether the absence covers at least one day of a range, e.g. of a week.
    /// </summary>
    /// <param name="firstDay">The first day of the range.</param>
    /// <param name="lastDay">The last day of the range, inclusive.</param>
    /// <returns><see langword="true"/> if the absence and the range share a day; otherwise <see langword="false"/>.</returns>
    public bool Overlaps(DateOnly firstDay, DateOnly lastDay) => From <= lastDay && firstDay <= To;

    private static DomainError? Validate(DateOnly? from, DateOnly? to, AbsenceKind? kind)
    {
        if (from is null)
        {
            return AbsenceErrors.FromRequired;
        }

        if (to is null)
        {
            return AbsenceErrors.ToRequired;
        }

        if (to < from)
        {
            return AbsenceErrors.ToBeforeFrom;
        }

        return kind is null || !Enum.IsDefined(kind.Value) ? AbsenceErrors.KindRequired : null;
    }
}
