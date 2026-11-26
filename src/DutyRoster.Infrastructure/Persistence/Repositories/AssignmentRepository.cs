using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IAssignmentRepository"/>.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class AssignmentRepository(DutyRosterDbContext dbContext) : IAssignmentRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Assignment>> GetByDateRangeAsync(
        DateOnly firstDay,
        DateOnly lastDay,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Assignment>()
            .Where(assignment => assignment.Date >= firstDay && assignment.Date <= lastDay)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public Task<Assignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Set<Assignment>().SingleOrDefaultAsync(assignment => assignment.Id == id, cancellationToken);

    /// <inheritdoc />
    public void Add(Assignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        dbContext.Set<Assignment>().Add(assignment);
    }

    /// <inheritdoc />
    public void Remove(Assignment assignment)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        dbContext.Set<Assignment>().Remove(assignment);
    }
}
