using Laneforge.Host.Features.LaneDeletions.Services;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.CancelLaneDeletion;

internal sealed class CancelLaneDeletionCommandHandler(LaneDeletionService deletions) : ICommandHandler<CancelLaneDeletionCommand>
{
    public async ValueTask<Unit> Handle(CancelLaneDeletionCommand command, CancellationToken cancellationToken)
    {
        await deletions.CancelAsync(command.RepositoryId, command.LaneId, cancellationToken);
        return Unit.Value;
    }
}
