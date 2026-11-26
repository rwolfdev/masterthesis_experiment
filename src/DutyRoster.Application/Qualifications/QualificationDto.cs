namespace DutyRoster.Application.Qualifications;

/// <summary>
/// A qualification as shown to the user.
/// </summary>
/// <param name="Id">The id of the qualification.</param>
/// <param name="Name">The name of the qualification.</param>
public sealed record QualificationDto(Guid Id, string Name);
