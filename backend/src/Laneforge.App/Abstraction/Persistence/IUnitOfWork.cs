using Laneforge.App.Abstraction.Events;
using Laneforge.Git.Abstraction.Transactions;

namespace Laneforge.App.Abstraction.Persistence;

internal interface IUnitOfWork : IAsyncDisposable
{
    ILaneforgeStore Store { get; }

    IGitTransaction Git { get; }

    IEventCollection Events { get; }

    Task CommitAsync(CancellationToken cancellationToken);
}
