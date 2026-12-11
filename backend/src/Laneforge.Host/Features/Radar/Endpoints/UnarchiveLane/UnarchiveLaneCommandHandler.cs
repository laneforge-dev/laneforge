using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.UnarchiveLane;

internal sealed class UnarchiveLaneCommandHandler(LaneArchiveService service)
    : ICommandHandler<UnarchiveLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(UnarchiveLaneCommand command, CancellationToken cancellationToken) =>
        await service.SetArchivedAsync(command.RepositoryId, command.LaneId, false, cancellationToken);
}
