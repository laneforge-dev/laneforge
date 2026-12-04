using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Exceptions;

namespace Laneforge.Host.Features.Repositories.Endpoints.RemoveRepository;

internal sealed class RemoveRepositoryCommandHandler(
    ILaneforgeDatabase database,
    ConflictRadarService radarService,
    AgentSessionManager sessions) : ICommandHandler<RemoveRepositoryCommand>
{
    public async ValueTask<Unit> Handle(RemoveRepositoryCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.FindAsync(command.RepositoryId, cancellationToken)
                         ?? throw new RepositoryNotFoundException(command.RepositoryId);
        await sessions.DeleteManagedSessionsAsync(repository.Id, null, cancellationToken);
        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(cancellationToken);

        radarService.Forget(command.RepositoryId);
        return Unit.Value;
    }
}
