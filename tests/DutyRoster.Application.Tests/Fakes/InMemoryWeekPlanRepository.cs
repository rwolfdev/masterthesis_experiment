using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Rules;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps week plans in memory. Added plans become visible only after the unit of work saved, like a database
/// repository; changes to loaded plans are visible immediately, like tracked entities.
/// </summary>
internal sealed class InMemoryWeekPlanRepository : IWeekPlanRepository
{
    private readonly List<WeekPlan> _stored = [];
    private readonly List<WeekPlan> _pending = [];

    public InMemoryWeekPlanRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pending);
            _pending.Clear();
        };
    }

    public IReadOnlyList<WeekPlan> Stored => _stored;

    public Task<WeekPlan?> GetByWeekAsync(IsoWeek week, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(plan => plan.Week == week));

    public Task<IReadOnlyList<WeekPlan>> GetApprovedAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<WeekPlan>>(_stored.Where(plan => plan.IsApproved).ToList());

    public void Add(WeekPlan plan) => _pending.Add(plan);

    /// <summary>
    /// Stores an approved plan for a week, as if it had been approved before.
    /// </summary>
    public WeekPlan SeedApproved(IsoWeek week)
    {
        var plan = WeekPlan.Create(week);
        plan.Approve(new CheckResult([]));
        _stored.Add(plan);
        return plan;
    }
}
