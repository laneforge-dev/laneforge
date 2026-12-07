using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Exceptions;

namespace Laneforge.Host.Features.Repositories.Endpoints.RemoveRepository;

internal sealed class RemoveRepositoryCommandHandler(
    ILaneforgeDatabase database,
    ConflictRadarService radarService,
    AgentSessionManager sessions,
    SessionRevisionService revisions) : ICommandHandler<RemoveRepositoryCommand>
{
    public async ValueTask<Unit> Handle(RemoveRepositoryCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.FindAsync(command.RepositoryId, cancellationToken)
                         ?? throw new RepositoryNotFoundException(command.RepositoryId);
        await sessions.DeleteManagedSessionsAsync(repository.Id, null, cancellationToken);
        var affected = await revisions.FindIdsAsync(session => session.RepositoryId == repository.Id, cancellationToken);
        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(cancellationToken);
        await revisions.TryBumpAllAsync(affected);

        radarService.Forget(command.RepositoryId);
        return Unit.Value;
    }
}
