using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Scheduling;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps assignments in memory. Additions and removals become visible only after the unit of work saved,
/// like a database repository.
/// </summary>
internal sealed class InMemoryAssignmentRepository : IAssignmentRepository
{
    private readonly List<Assignment> _stored = [];
    private readonly List<Assignment> _pendingAdditions = [];
    private readonly List<Assignment> _pendingRemovals = [];

    public InMemoryAssignmentRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pendingAdditions);
            _stored.RemoveAll(_pendingRemovals.Contains);
            _pendingAdditions.Clear();
            _pendingRemovals.Clear();
        };
    }

    public IReadOnlyList<Assignment> Stored => _stored;

    public Task<IReadOnlyList<Assignment>> GetByDateRangeAsync(
        DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Assignment>>(
            _stored.Where(assignment => assignment.Date >= firstDay && assignment.Date <= lastDay).ToList());

    public Task<Assignment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(assignment => assignment.Id == id));

    public void Add(Assignment assignment) => _pendingAdditions.Add(assignment);

    public void Remove(Assignment assignment) => _pendingRemovals.Add(assignment);

    public Assignment Seed(Guid employeeId, Guid shiftTypeId, DateOnly date)
    {
        var assignment = Assignment.Create(employeeId, shiftTypeId, date);
        _stored.Add(assignment);
        return assignment;
    }
}
