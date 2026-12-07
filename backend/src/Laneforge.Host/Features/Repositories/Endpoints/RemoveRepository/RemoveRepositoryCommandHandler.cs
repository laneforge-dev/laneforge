using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.Repositories.Exceptions;

namespace Laneforge.Host.Features.Repositories.Endpoints.RemoveRepository;

internal sealed class RemoveRepositoryCommandHandler(
    ILaneforgeDatabase database,
    ConflictRadarService radarService,
    AgentSessionManager sessions,
    AgentSessionWriter writer) : ICommandHandler<RemoveRepositoryCommand>
{
    public async ValueTask<Unit> Handle(RemoveRepositoryCommand command, CancellationToken cancellationToken)
    {
        var repository = await database.Repositories.FindAsync(command.RepositoryId, cancellationToken)
                         ?? throw new RepositoryNotFoundException(command.RepositoryId);
        await sessions.DeleteManagedSessionsAsync(repository.Id, null, cancellationToken);
        var affected = (await database.AgentSessions
            .Where(session => session.RepositoryId == repository.Id)
            .ToListAsync(cancellationToken)).Select(session => session.Id);
        database.Repositories.Remove(repository);
        await database.SaveChangesAsync(cancellationToken);
        await writer.TryTouchAllAsync(affected);

        radarService.Forget(command.RepositoryId);
        return Unit.Value;
    }
}
