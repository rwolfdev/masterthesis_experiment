using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Absences;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps absences in memory. Additions and removals become visible only after the unit of work saved,
/// like a database repository.
/// </summary>
internal sealed class InMemoryAbsenceRepository : IAbsenceRepository
{
    private readonly List<Absence> _stored = [];
    private readonly List<Absence> _pendingAdditions = [];
    private readonly List<Absence> _pendingRemovals = [];

    public InMemoryAbsenceRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pendingAdditions);
            _stored.RemoveAll(_pendingRemovals.Contains);
            _pendingAdditions.Clear();
            _pendingRemovals.Clear();
        };
    }

    public IReadOnlyList<Absence> Stored => _stored;

    public Task<IReadOnlyList<Absence>> GetByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Absence>>(_stored.Where(absence => absence.EmployeeId == employeeId).ToList());

    public Task<IReadOnlyList<Absence>> GetOverlappingAsync(
        DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Absence>>(_stored.Where(absence => absence.Overlaps(firstDay, lastDay)).ToList());

    public Task<Absence?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(absence => absence.Id == id));

    public void Add(Absence absence) => _pendingAdditions.Add(absence);

    public void Remove(Absence absence) => _pendingRemovals.Add(absence);

    public Absence Seed(Guid employeeId, DateOnly from, DateOnly to, AbsenceKind kind)
    {
        var absence = Absence.Create(employeeId, from, to, kind).Value;
        _stored.Add(absence);
        return absence;
    }
}
