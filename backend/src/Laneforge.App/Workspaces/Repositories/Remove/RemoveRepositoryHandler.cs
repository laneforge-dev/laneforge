using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.Remove;

internal sealed class RemoveRepositoryHandler(ILaneforgeStore store, RepositoryCleanup cleanup) : ICommandHandler<RemoveRepositoryCommand>
{
    public async ValueTask<Unit> Handle(RemoveRepositoryCommand command, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(command.RepositoryId, cancellationToken);
        await cleanup.RemoveAsync(repository, cancellationToken);
        return Unit.Value;
    }
}
