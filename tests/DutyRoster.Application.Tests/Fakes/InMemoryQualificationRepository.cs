using DutyRoster.Application.Abstractions;
using DutyRoster.Domain.Qualifications;

namespace DutyRoster.Application.Tests.Fakes;

/// <summary>
/// Keeps qualifications in memory. Added entries become visible only after the unit of work saved,
/// like a database repository.
/// </summary>
internal sealed class InMemoryQualificationRepository : IQualificationRepository
{
    private readonly List<Qualification> _stored = [];
    private readonly List<Qualification> _pending = [];

    public InMemoryQualificationRepository(FakeUnitOfWork unitOfWork)
    {
        unitOfWork.Saving += () =>
        {
            _stored.AddRange(_pending);
            _pending.Clear();
        };
    }

    public IReadOnlyList<Qualification> Stored => _stored;

    public Task<IReadOnlyList<Qualification>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Qualification>>(_stored.ToList());

    public Task<Qualification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_stored.SingleOrDefault(qualification => qualification.Id == id));

    public void Add(Qualification qualification) => _pending.Add(qualification);

    public void Seed(params string[] names)
    {
        foreach (var name in names)
        {
            _stored.Add(Qualification.Create(name).Value);
        }
    }
}
