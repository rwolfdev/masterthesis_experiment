using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.ShiftTypes;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IShiftTypeRepository"/>.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class ShiftTypeRepository(DutyRosterDbContext dbContext) : IShiftTypeRepository
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ShiftType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<ShiftType>().ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <inheritdoc />
    public Task<ShiftType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Set<ShiftType>().SingleOrDefaultAsync(shiftType => shiftType.Id == id, cancellationToken);

    /// <inheritdoc />
    public void Add(ShiftType shiftType)
    {
        ArgumentNullException.ThrowIfNull(shiftType);
        dbContext.Set<ShiftType>().Add(shiftType);
    }
}
