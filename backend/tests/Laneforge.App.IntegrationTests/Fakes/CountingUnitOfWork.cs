using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.Git.Abstraction.Transactions;

namespace Laneforge.App.IntegrationTests.Fakes;

internal sealed class CountingUnitOfWork(IUnitOfWork inner, CountingUnitOfWorkFactory owner) : IUnitOfWork
{
    public ILaneforgeStore Store => inner.Store;

    public IGitTransaction Git => inner.Git;

    public IEventCollection Events => inner.Events;

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        owner.RecordCommit();
        await inner.CommitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => inner.DisposeAsync();
}
