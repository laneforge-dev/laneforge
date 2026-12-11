using Laneforge.Contracts.Features.LaneDeletions.Models;
using Laneforge.Host.Features.LaneDeletions.Services;

namespace Laneforge.Host.Features.LaneDeletions.Endpoints.DeleteLane;

internal sealed class DeleteLaneCommandHandler(LaneDeletionService deletions)
    : ICommandHandler<DeleteLaneCommand, LaneDeletionResultContract>
{
    public async ValueTask<LaneDeletionResultContract> Handle(DeleteLaneCommand command, CancellationToken cancellationToken) =>
        await deletions.RequestAsync(command.RepositoryId, command.LaneId, command.Request, cancellationToken);
}
