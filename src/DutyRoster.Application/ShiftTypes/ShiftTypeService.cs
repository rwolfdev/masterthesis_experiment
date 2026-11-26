using DutyRoster.Application.Abstractions;
using DutyRoster.Application.Approval;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.ShiftTypes;

/// <summary>
/// The use cases for maintaining shift types: create, change and list (US-4).
/// Shift types cannot be deleted (K-10); the on-call duty is provided by the system and cannot be changed (K-7, AN-4).
/// </summary>
/// <param name="shiftTypes">The shift type repository.</param>
/// <param name="unitOfWork">The unit of work that persists the changes.</param>
/// <param name="revalidator">
/// Saves a changed shift type and re-evaluates the approved plans, which can lose their approval by changed
/// times (A-9, K-9). A new shift type has no assignments and cannot cause a violation.
/// </param>
public sealed class ShiftTypeService(IShiftTypeRepository shiftTypes, IUnitOfWork unitOfWork, ApprovalRevalidator revalidator)
{
    /// <summary>
    /// Lists all shift types including the on-call duty, sorted by name.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All shift types sorted by name.</returns>
    public async Task<IReadOnlyList<ShiftTypeDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var all = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);

        // Linguistic comparison keeps umlauts next to their base letter, independent of the server culture (R-7).
        return all
            .OrderBy(shiftType => shiftType.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(ToDto)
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
        return shiftType is null ? null : ToDto(shiftType);
    }

    /// <summary>
    /// Creates a work shift type.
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
    public async Task<Result<Guid>> CreateAsync(
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        CancellationToken cancellationToken = default)
    {
        var created = ShiftType.CreateWork(name, start, end, requiredStaff);
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error!);
        }

        var shiftType = created.Value;
        if (await IsNameTakenAsync(shiftType.Name, shiftType.Id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure<Guid>(ShiftTypeErrors.NameNotUnique);
        }

        shiftTypes.Add(shiftType);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(shiftType.Id);
    }

    /// <summary>
    /// Changes name, times and required staff of a work shift type. Existing assignments refer to the
    /// shift type by id, so the rule check uses the new values (A-9).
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
    public async Task<Result> UpdateAsync(
        Guid id,
        string? name,
        TimeOnly? start,
        TimeOnly? end,
        int? requiredStaff,
        CancellationToken cancellationToken = default)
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

        var updated = shiftType.Update(name, start, end, requiredStaff);
        if (updated.IsFailure)
        {
            return updated;
        }

        await revalidator.SaveChangesAndRevalidateAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static ShiftTypeDto ToDto(ShiftType shiftType) => new(
        shiftType.Id,
        shiftType.Name,
        shiftType.Kind,
        shiftType.Start,
        shiftType.End,
        shiftType.Duration,
        shiftType.CrossesMidnight,
        shiftType.RequiredStaff);

    private async Task<bool> IsNameTakenAsync(string? name, Guid ownId, CancellationToken cancellationToken)
    {
        // The list is small; comparing in memory keeps the domain definition of "same name" authoritative.
        var all = await shiftTypes.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Any(other => other.Id != ownId && other.HasName(name));
    }
}
