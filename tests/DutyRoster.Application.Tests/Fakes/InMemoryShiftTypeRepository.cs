using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps shift types in memory and, like the database seed, starts with the on-call duty.
/// Added entries become visible only after the unit of work saved, like a database repository.
/// </summary>
internal sealed class InMemoryShiftTypeRepository : IShiftTypeRepository
{
    private readonly List<ShiftType> _stored = [ShiftType.CreateOnCall("Rufdienst")];
    private readonly List<ShiftType> _pending = [];

    public InMemoryShiftTypeRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pending);
            _pending.Clear();
        };
    }

    public IReadOnlyList<ShiftType> Stored => _stored;

    public Task<IReadOnlyList<ShiftType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ShiftType>>(_stored.ToList());

    public Task<ShiftType?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(shiftType => shiftType.Id == id));

    public void Add(ShiftType shiftType) => _pending.Add(shiftType);

    public ShiftType SeedWork(string name, TimeOnly start, TimeOnly end, int requiredStaff)
    {
        var shiftType = ShiftType.CreateWork(name, start, end, requiredStaff).Value;
        _stored.Add(shiftType);
        return shiftType;
    }
}
