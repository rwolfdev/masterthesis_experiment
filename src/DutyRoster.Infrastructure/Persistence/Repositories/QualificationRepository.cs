using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Qualifications;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IQualificationRepository"/>.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class QualificationRepository(DutyRosterDbContext dbContext) : IQualificationRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Qualification>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<Qualification>().ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<Qualification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Qualification>().SingleOrDefaultAsync(qualification => qualification.Id == id, cancellationToken);

    /// <inheritdoc />
    public void Add(Qualification qualification)
    {
        ArgumentNullException.ThrowIfNull(qualification);
        dbContext.Set<Qualification>().Add(qualification);
    }
}
