using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace DutyRoster.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of <see cref="IWeekPlanRepository"/>.
/// </summary>
/// <param name="dbContext">The database context of the current scope.</param>
internal sealed class WeekPlanRepository(DutyRosterDbContext dbContext) : IWeekPlanRepository
{
    /// <inheritdoc />
    public Task<WeekPlan?> GetByWeekAsync(IsoWeek week, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(week);
        return dbContext.Set<WeekPlan>().SingleOrDefaultAsync(
            plan => EF.Property<int>(plan, WeekPlanConfiguration.YearField) == week.Year
                && EF.Property<int>(plan, WeekPlanConfiguration.NumberField) == week.Number,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<WeekPlan>> GetApprovedAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Set<WeekPlan>()
            .Where(plan => plan.IsApproved)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    /// <inheritdoc />
    public void Add(WeekPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        dbContext.Set<WeekPlan>().Add(plan);
    }
}
