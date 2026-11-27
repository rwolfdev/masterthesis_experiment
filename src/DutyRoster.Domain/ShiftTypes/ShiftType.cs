using DutyRoster.Domain.Common;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Domain.ShiftTypes;

/// <summary>
/// A shift type: either a work shift with start, end and required staff, or the system-defined
/// all-day on-call duty (K-1, K-7). Shift types cannot be deleted (K-10).
/// </summary>
public sealed class ShiftType
{
    /// <summary>
    /// The fixed id of the system-defined on-call shift type (R-5).
    /// </summary>
    public static readonly Guid OnCallId = Guid.Parse("00000000-0000-0000-0000-00000000ca11");

    private readonly List<QualificationRequirement> _qualificationRequirements = [];

    private ShiftType(Guid id, string name, ShiftKind kind, TimeOnly? start, TimeOnly? end, int? requiredStaff)
    {
        Id = id;
        Name = name;
        Kind = kind;
        Start = start;
        End = end;
        RequiredStaff = requiredStaff;
    }

    /// <summary>
    /// Gets the identifier of the shift type.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the name of the shift type, without leading or trailing white space.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the kind of the shift type.
    /// </summary>
    public ShiftKind Kind { get; }

    /// <summary>
    /// Gets the start time of a work shift, or <see langword="null"/> for the on-call duty.
    /// </summary>
    public TimeOnly? Start { get; private set; }

    /// <summary>
    /// Gets the end time of a work shift, or <see langword="null"/> for the on-call duty.
    /// </summary>
    public TimeOnly? End { get; private set; }

    /// <summary>
    /// Gets the number of persons needed on each day of the week (K-5), or <see langword="null"/> for the on-call duty.
    /// </summary>
    public int? RequiredStaff { get; private set; }

    /// <summary>
    /// Gets the minimum numbers of qualified persons needed on each day, at most one per qualification (CR-1);
    /// always empty for the on-call duty (CR-5).
    /// </summary>
    public IReadOnlyCollection<QualificationRequirement> QualificationRequirements => _qualificationRequirements.AsReadOnly();

    /// <summary>
    /// Gets a value indicating whether this is the all-day on-call duty.
    /// </summary>
    public bool IsOnCall => Kind == ShiftKind.OnCall;

    /// <summary>
    /// Gets a value indicating whether a work shift ends on the next calendar day, i.e. its end is not after its start (K-2).
    /// </summary>
    public bool CrossesMidnight => !IsOnCall && End <= Start;

    /// <summary>
    /// Gets the length of a work shift, including the part after midnight; <see cref="TimeSpan.Zero"/> for the
    /// on-call duty, which does not count as working time (product spec 3.5).
    /// </summary>
    public TimeSpan Duration => IsOnCall ? TimeSpan.Zero : GetPeriod(DateOnly.MinValue).Duration;

    /// <summary>
    /// Creates a new work shift type with a new identifier.
    /// </summary>
    /// <param name="name">The name; leading and trailing white space is removed.</param>
    /// <param name="start">The start time.</param>
    /// <param name="end">The end time; an end not after the start means the shift crosses midnight.</param>
    /// <param name="requiredStaff">The number of persons needed per day; at least one.</param>
    /// <returns>The new shift type without qualification requirements, or the first validation error (A-7).</returns>
    public static Result<ShiftType> CreateWork(string? name, TimeOnly? start, TimeOnly? end, int? requiredStaff) =>
        CreateWork(name, start, end, requiredStaff, []);

    /// <summary>
    /// Creates a new work shift type with qualification requirements and a new identifier.
    /// </summary>
    /// <param name="name">The name; leading and trailing white space is removed.</param>
    /// <param name="start">The start time.</param>
    /// <param name="end">The end time; an end not after the start means the shift crosses midnight.</param>
    /// <param name="requiredStaff">The number of persons needed per day; at least one.</param>
    /// <param name="qualificationRequirements">The qualification requirements; at most one per qualification.</param>
    /// <returns>The new shift type, or the first validation error (A-7, CR-1, CR-2).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="qualificationRequirements"/> or one of its elements is <see langword="null"/>.</exception>
    public static Result<ShiftType> CreateWork(
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        IEnumerable<QualificationRequirement> qualificationRequirements)
    {
        var requirements = ToCheckedList(qualificationRequirements);
        var error = Validate(name, start, end, requiredStaff) ?? ValidateRequirements(requirements, requiredStaff!.Value);
        if (error is not null)
        {
            return Result.Failure<ShiftType>(error);
        }

        var shiftType = new ShiftType(Guid.CreateVersion7(), name!.Trim(), ShiftKind.Work, start, end, requiredStaff);
        shiftType._qualificationRequirements.AddRange(requirements);
        return Result.Success(shiftType);
    }

    /// <summary>
    /// Creates the system-defined on-call shift type with the fixed id <see cref="OnCallId"/>.
    /// </summary>
    /// <param name="name">The display name, provided by the system.</param>
    /// <returns>The on-call shift type.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is missing.</exception>
    public static ShiftType CreateOnCall(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new ShiftType(OnCallId, name.Trim(), ShiftKind.OnCall, null, null, null);
    }

    /// <summary>
    /// Changes name, times and required staff of a work shift type and keeps its qualification requirements.
    /// Nothing is changed if a value is invalid.
    /// </summary>
    /// <param name="name">The new name; leading and trailing white space is removed.</param>
    /// <param name="start">The new start time.</param>
    /// <param name="end">The new end time.</param>
    /// <param name="requiredStaff">The new number of persons needed per day; not less than any kept requirement (CR-2).</param>
    /// <returns>Success, <see cref="ShiftTypeErrors.OnCallNotEditable"/>, or the first validation error (A-7, CR-2).</returns>
    public Result Update(string? name, TimeOnly? start, TimeOnly? end, int? requiredStaff) =>
        Update(name, start, end, requiredStaff, _qualificationRequirements.ToList());

    /// <summary>
    /// Changes name, times, required staff and qualification requirements of a work shift type.
    /// Nothing is changed if a value is invalid.
    /// </summary>
    /// <param name="name">The new name; leading and trailing white space is removed.</param>
    /// <param name="start">The new start time.</param>
    /// <param name="end">The new end time.</param>
    /// <param name="requiredStaff">The new number of persons needed per day.</param>
    /// <param name="qualificationRequirements">The new qualification requirements; they replace the current ones.</param>
    /// <returns>Success, <see cref="ShiftTypeErrors.OnCallNotEditable"/>, or the first validation error (A-7, CR-1, CR-2).</returns>
    /// <exception cref="ArgumentNullException"><paramref name="qualificationRequirements"/> or one of its elements is <see langword="null"/>.</exception>
    public Result Update(
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        IEnumerable<QualificationRequirement> qualificationRequirements)
    {
        var requirements = ToCheckedList(qualificationRequirements);
        if (IsOnCall)
        {
            return Result.Failure(ShiftTypeErrors.OnCallNotEditable);
        }

        var error = Validate(name, start, end, requiredStaff) ?? ValidateRequirements(requirements, requiredStaff!.Value);
        if (error is not null)
        {
            return Result.Failure(error);
        }

        Name = name!.Trim();
        Start = start;
        End = end;
        RequiredStaff = requiredStaff;
        ReplaceRequirements(requirements);
        return Result.Success();
    }

    /// <summary>
    /// Gets the actual period of a work shift that begins on <paramref name="date"/>, including the part
    /// after midnight (K-2).
    /// </summary>
    /// <param name="date">The calendar day the shift begins on.</param>
    /// <returns>The period of the shift on that day.</returns>
    /// <exception cref="InvalidOperationException">This is the on-call duty, which has no times.</exception>
    public TimePeriod GetPeriod(DateOnly date)
    {
        if (IsOnCall)
        {
            throw new InvalidOperationException("The on-call duty is all-day and has no period.");
        }

        var endDate = CrossesMidnight ? date.AddDays(1) : date;
        return new TimePeriod(date.ToDateTime(Start!.Value), endDate.ToDateTime(End!.Value));
    }

    /// <summary>
    /// Determines whether the shift type has the given name in the sense of name uniqueness:
    /// leading and trailing white space and differences in case are ignored (A-7, AN-3).
    /// </summary>
    /// <param name="name">The name to compare with.</param>
    /// <returns><see langword="true"/> if the names are considered equal; otherwise <see langword="false"/>.</returns>
    public bool HasName(string? name) =>
        name is not null && string.Equals(Name, name.Trim(), StringComparison.OrdinalIgnoreCase);

    private static DomainError? Validate(string? name, TimeOnly? start, TimeOnly? end, int? requiredStaff)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ShiftTypeErrors.NameRequired;
        }

        if (start is null)
        {
            return ShiftTypeErrors.StartRequired;
        }

        if (end is null)
        {
            return ShiftTypeErrors.EndRequired;
        }

        if (start == end)
        {
            return ShiftTypeErrors.StartEqualsEnd;
        }

        return requiredStaff is null or < 1 ? ShiftTypeErrors.RequiredStaffInvalid : null;
    }

    private static DomainError? ValidateRequirements(List<QualificationRequirement> requirements, int requiredStaff)
    {
        if (requirements.Exists(requirement => requirement.MinimumCount < 1))
        {
            return ShiftTypeErrors.RequirementMinimumCountInvalid;
        }

        if (requirements.Exists(requirement => requirement.MinimumCount > requiredStaff))
        {
            return ShiftTypeErrors.RequirementExceedsRequiredStaff;
        }

        var distinctQualifications = requirements.Select(requirement => requirement.QualificationId).Distinct().Count();
        return distinctQualifications < requirements.Count ? ShiftTypeErrors.RequirementDuplicate : null;
    }

    private static List<QualificationRequirement> ToCheckedList(IEnumerable<QualificationRequirement> qualificationRequirements)
    {
        ArgumentNullException.ThrowIfNull(qualificationRequirements);
        var requirements = qualificationRequirements.ToList();
        if (requirements.Contains(null!))
        {
            throw new ArgumentNullException(nameof(qualificationRequirements), "A qualification requirement is null.");
        }

        return requirements;
    }

    private void ReplaceRequirements(List<QualificationRequirement> requirements)
    {
        // Unchanged requirements are kept as they are, so persistence only sees the actual difference.
        _qualificationRequirements.RemoveAll(existing => !requirements.Contains(existing));
        var added = requirements.Where(requirement => !_qualificationRequirements.Contains(requirement)).ToList();
        _qualificationRequirements.AddRange(added);
    }
}
