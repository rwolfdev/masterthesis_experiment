using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Application.Qualifications;

/// <summary>
/// The use cases for maintaining the qualification catalog: create, rename and list (US-2).
/// Qualifications cannot be deleted (K-10).
/// </summary>
/// <param name="qualifications">The qualification repository.</param>
/// <param name="unitOfWork">The unit of work that persists the changes.</param>
public sealed class QualificationService(IQualificationRepository qualifications, IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Lists all qualifications, sorted by name.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>All qualifications sorted by name.</returns>
    public async Task<IReadOnlyList<QualificationDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var all = await qualifications.GetAllAsync(cancellationToken).ConfigureAwait(false);

        // Linguistic comparison keeps umlauts next to their base letter, independent of the server culture.
        return all
            .OrderBy(qualification => qualification.Name, StringComparer.InvariantCultureIgnoreCase)
            .Select(ToDto)
            .ToList();
    }

    /// <summary>
    /// Gets a single qualification.
    /// </summary>
    /// <param name="id">The id of the qualification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The qualification, or <see langword="null"/> if none exists with this id.</returns>
    public async Task<QualificationDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var qualification = await qualifications.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return qualification is null ? null : ToDto(qualification);
    }

    /// <summary>
    /// Creates a qualification.
    /// </summary>
    /// <param name="name">The name of the new qualification.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The id of the new qualification, or <see cref="QualificationErrors.NameRequired"/>
    /// or <see cref="QualificationErrors.NameNotUnique"/>; then nothing is stored.
    /// </returns>
    public async Task<Result<Guid>> CreateAsync(string? name, CancellationToken cancellationToken = default)
    {
        var created = Qualification.Create(name);
        if (created.IsFailure)
        {
            return Result.Failure<Guid>(created.Error!);
        }

        var qualification = created.Value;
        if (await IsNameTakenAsync(qualification.Name, qualification.Id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure<Guid>(QualificationErrors.NameNotUnique);
        }

        qualifications.Add(qualification);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success(qualification.Id);
    }

    /// <summary>
    /// Renames a qualification. Employees refer to qualifications by id, so they show the new name.
    /// </summary>
    /// <param name="id">The id of the qualification.</param>
    /// <param name="name">The new name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// Success, or <see cref="QualificationErrors.NotFound"/>, <see cref="QualificationErrors.NameRequired"/>
    /// or <see cref="QualificationErrors.NameNotUnique"/>; then nothing is stored.
    /// </returns>
    public async Task<Result> RenameAsync(Guid id, string? name, CancellationToken cancellationToken = default)
    {
        var qualification = await qualifications.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (qualification is null)
        {
            return Result.Failure(QualificationErrors.NotFound);
        }

        if (await IsNameTakenAsync(name, id, cancellationToken).ConfigureAwait(false))
        {
            return Result.Failure(QualificationErrors.NameNotUnique);
        }

        var renamed = qualification.Rename(name);
        if (renamed.IsFailure)
        {
            return renamed;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static QualificationDto ToDto(Qualification qualification) => new(qualification.Id, qualification.Name);

    private async Task<bool> IsNameTakenAsync(string? name, Guid ownId, CancellationToken cancellationToken)
    {
        // The catalog is small; comparing in memory keeps the domain definition of "same name" authoritative.
        var all = await qualifications.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return all.Any(other => other.Id != ownId && other.HasName(name));
    }
}
