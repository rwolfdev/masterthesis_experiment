using DutyRoster.Domain.Common;

namespace DutyRoster.Domain.Qualifications;

/// <summary>
/// A qualification from the maintained catalog that can be assigned to employees.
/// Qualifications cannot be deleted (K-10).
/// </summary>
public sealed class Qualification
{
    private Qualification(Guid id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>
    /// Gets the identifier of the qualification.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the name of the qualification, without leading or trailing white space.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Creates a new qualification with a new identifier.
    /// </summary>
    /// <param name="name">The name; leading and trailing white space is removed.</param>
    /// <returns>The new qualification, or <see cref="QualificationErrors.NameRequired"/> if the name is missing.</returns>
    public static Result<Qualification> Create(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<Qualification>(QualificationErrors.NameRequired);
        }

        return Result.Success(new Qualification(Guid.CreateVersion7(), name.Trim()));
    }

    /// <summary>
    /// Changes the name of the qualification.
    /// </summary>
    /// <param name="name">The new name; leading and trailing white space is removed.</param>
    /// <returns>Success, or <see cref="QualificationErrors.NameRequired"/> if the name is missing; then the name is unchanged.</returns>
    public Result Rename(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure(QualificationErrors.NameRequired);
        }

        Name = name.Trim();
        return Result.Success();
    }

    /// <summary>
    /// Determines whether the qualification has the given name in the sense of name uniqueness:
    /// leading and trailing white space and differences in case are ignored (A-7, AN-3).
    /// </summary>
    /// <param name="name">The name to compare with.</param>
    /// <returns><see langword="true"/> if the names are considered equal; otherwise <see langword="false"/>.</returns>
    public bool HasName(string? name) =>
        name is not null && string.Equals(Name, name.Trim(), StringComparison.OrdinalIgnoreCase);
}
