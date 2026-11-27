using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.ShiftTypes;

/// <summary>
/// The use cases for maintaining shift types: create, change and list, including their qualification requirements
/// (US-4, US-16). Shift types cannot be deleted (K-10); the on-call duty is provided by the system and cannot be
/// changed (K-7, AN-4).
/// </summary>
/// <param name="shiftTypes">The shift type repository.</param>
/// <param name="qualifications">The qualification repository, used to check and resolve required qualifications.</param>
/// <param name="unitOfWork">The unit of work that persists the changes.</param>
/// <param name="revalidator">
/// Saves a changed shift type and re-evaluates the approved plans, which can lose their approval by changed
/// times (A-9, K-9). A new shift type has no assignments and cannot cause a violation.
/// </param>
public sealed class ShiftTypeService(
    IShiftTypeRepository shiftTypes,
    IQualificationRepository qualifications,
    IUnitOfWork unitOfWork,
    ApprovalRevalidator revalidator)
{
    /// <summary>
    /// Lists all shift types including the on-call duty, sorted by name.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All shift types sorted by name.</returns>
    public async Task<IReadOnlyList<ShiftTypeDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var all = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);
        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);

        // Linguistic comparison keeps umlauts next to their base letter, independent of the server culture (R-7).
        return all
            .OrderBy(shiftType => shiftType.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(shiftType => ToDto(shiftType, catalog))
            .ToList();
    }

    /// <summary>
    /// Gets a single shift type.
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The shift type, or <see langword="null"/> if none exists with this id.</returns>
    public async Task<ShiftTypeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var shiftType = await shiftTypes.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (shiftType is null)
        {
            return null;
        }

        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);
        return ToDto(shiftType, catalog);
    }

    /// <summary>
    /// Creates a work shift type without qualification requirements.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="start">The start time.</param>
    /// <param name="end">The end time; an end not after the start means the shift crosses midnight.</param>
    /// <param name="requiredStaff">The number of persons needed per day.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new shift type, a validation error of <see cref="ShiftTypeErrors"/> or
    /// <see cref="ShiftTypeErrors.NameNotUnique"/>; then nothing is stored.
    /// </returns>
    public Task<Result<Guid>> CreateAsync(
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        CancellationToken cancellationToken = default) =>
        CreateAsync(name, start, end, requiredStaff, [], cancellationToken);

    /// <summary>
    /// Creates a work shift type with qualification requirements (US-16).
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="start">The start time.</param>
    /// <param name="end">The end time; an end not after the start means the shift crosses midnight.</param>
    /// <param name="requiredStaff">The number of persons needed per day.</param>
    /// <param name="qualificationRequirements">The qualification requirements; at most one per qualification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new shift type, a validation error of <see cref="ShiftTypeErrors"/>,
    /// <see cref="ShiftTypeErrors.NameNotUnique"/> or <see cref="ShiftTypeErrors.RequirementQualificationNotFound"/>;
    /// then nothing is stored.
    /// </returns>
    public async Task<Result<Guid>> CreateAsync(
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        IReadOnlyCollection<QualificationRequirement> qualificationRequirements,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(qualificationRequirements);

        var created = ShiftType.CreateWork(name, start, end, requiredStaff, qualificationRequirements);
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error!);
        }

        var shiftType = created.Value;
        if (await IsNameTakenAsync(shiftType.Name, shiftType.Id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure<Guid>(ShiftTypeErrors.NameNotUnique);
        }

        if (!await AllQualificationsExistAsync(qualificationRequirements, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure<Guid>(ShiftTypeErrors.RequirementQualificationNotFound);
        }

        shiftTypes.Add(shiftType);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(shiftType.Id);
    }

    /// <summary>
    /// Changes name, times and required staff of a work shift type and keeps its qualification requirements.
    /// Existing assignments refer to the shift type by id, so the rule check uses the new values (A-9).
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="name">The new name.</param>
    /// <param name="start">The new start time.</param>
    /// <param name="end">The new end time.</param>
    /// <param name="requiredStaff">The new number of persons needed per day.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="ShiftTypeErrors.NotFound"/>, <see cref="ShiftTypeErrors.OnCallNotEditable"/>,
    /// <see cref="ShiftTypeErrors.NameNotUnique"/> or a validation error; then nothing is stored.
    /// </returns>
    public Task<Result> UpdateAsync(
        Guid id,
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        CancellationToken cancellationToken = default) =>
        UpdateCoreAsync(id, name, start, end, requiredStaff, null, cancellationToken);

    /// <summary>
    /// Changes name, times, required staff and qualification requirements of a work shift type (US-16 AK 7).
    /// Existing assignments refer to the shift type by id, so the rule check uses the new values (A-9).
    /// </summary>
    /// <param name="id">The id of the shift type.</param>
    /// <param name="name">The new name.</param>
    /// <param name="start">The new start time.</param>
    /// <param name="end">The new end time.</param>
    /// <param name="requiredStaff">The new number of persons needed per day.</param>
    /// <param name="qualificationRequirements">The new qualification requirements; they replace the current ones.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="ShiftTypeErrors.NotFound"/>, <see cref="ShiftTypeErrors.OnCallNotEditable"/>,
    /// <see cref="ShiftTypeErrors.NameNotUnique"/>, <see cref="ShiftTypeErrors.RequirementQualificationNotFound"/>
    /// or a validation error; then nothing is stored.
    /// </returns>
    public Task<Result> UpdateAsync(
        Guid id,
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        IReadOnlyCollection<QualificationRequirement> qualificationRequirements,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(qualificationRequirements);
        if (qualificationRequirements.Contains(null!))
        {
            throw new ArgumentNullException(nameof(qualificationRequirements), "A qualification requirement is null.");
        }

        return UpdateCoreAsync(id, name, start, end, requiredStaff, qualificationRequirements, cancellationToken);
    }

    private static ShiftTypeDto ToDto(ShiftType shiftType, Dictionary<Guid, Qualification> catalog) => new(
        shiftType.Id,
        shiftType.Name,
        shiftType.Kind,
        shiftType.Start,
        shiftType.End,
        shiftType.Duration,
        shiftType.CrossesMidnight,
        shiftType.RequiredStaff,
        shiftType.QualificationRequirements
            .Where(requirement => catalog.ContainsKey(requirement.QualificationId))
            .Select(requirement => new QualificationRequirementDto(
                requirement.QualificationId, catalog[requirement.QualificationId].Name, requirement.MinimumCount))
            .OrderBy(requirement => requirement.QualificationName, StringComparer.InvariantCultureIgnoreCase)
            .ToList());

    private async Task<Result> UpdateCoreAsync(
        Guid id,
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        IReadOnlyCollection<QualificationRequirement>? qualificationRequirements,
        CancellationToken cancellationToken)
    {
        var shiftType = await shiftTypes.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (shiftType is null)
        {
            return Result.Failure(ShiftTypeErrors.NotFound);
        }

        if (shiftType.IsOnCall)
        {
            return Result.Failure(ShiftTypeErrors.OnCallNotEditable);
        }

        if (await IsNameTakenAsync(name, id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure(ShiftTypeErrors.NameNotUnique);
        }

        if (qualificationRequirements is not null
            && !await AllQualificationsExistAsync(qualificationRequirements, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure(ShiftTypeErrors.RequirementQualificationNotFound);
        }

        var updated = qualificationRequirements is null
            ? shiftType.Update(name, start, end, requiredStaff)
            : shiftType.Update(name, start, end, requiredStaff, qualificationRequirements);
        if (updated.IsFailure)
        {
            return updated;
        }

        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<bool> IsNameTakenAsync(string? name, Guid ownId, CancellationToken cancellationToken)
    {
        // The list is small; comparing in memory keeps the domain definition of "same name" authoritative.
        var all = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Any(other => other.Id != ownId && other.HasName(name));
    }

    private async Task<Dictionary<Guid, Qualification>> LoadCatalogAsync(CancellationToken cancellationToken)
    {
        var all = await qualifications.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.ToDictionary(qualification => qualification.Id);
    }

    private async Task<bool> AllQualificationsExistAsync(
        IEnumerable<QualificationRequirement> qualificationRequirements, CancellationToken cancellationToken)
    {
        var catalog = await LoadCatalogAsync(cancellationToken).ConfigureAwait(false);
        return qualificationRequirements.All(requirement => catalog.ContainsKey(requirement.QualificationId));
    }
}
