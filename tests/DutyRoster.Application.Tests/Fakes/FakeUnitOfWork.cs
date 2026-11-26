using DutyRoster.Application.Abstractions;

namespace DutyRoster.Application.Tests.Fakes;

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public event Action? Saving;

    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        Saving?.Invoke();
        return Task.FromResult(0);
    }
}
