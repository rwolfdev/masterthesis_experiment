using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Absences;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAbsenceRepository"/>.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class AbsenceRepository(DutyRosterDbContext dbContext) : IAbsenceRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Absence>> GetByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<Absence>()
            .Where(absence => absence.EmployeeId == employeeId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Absence>> GetOverlappingAsync(
        DateOnly firstDay,
        DateOnly lastDay,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Absence>()
            .Where(absence => absence.From <= lastDay && firstDay <= absence.To)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public Task<Absence?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Absence>().SingleOrDefaultAsync(absence => absence.Id == id, cancellationToken);

    /// <inheritdoc />
    public void Add(Absence absence)
    {
        ArgumentNullException.ThrowIfNull(absence);
        dbContext.Set<Absence>().Add(absence);
    }

    /// <inheritdoc />
    public void Remove(Absence absence)
    {
        ArgumentNullException.ThrowIfNull(absence);
        dbContext.Set<Absence>().Remove(absence);
    }
}
