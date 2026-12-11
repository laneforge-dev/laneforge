using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Radar.Endpoints.ArchiveLane;

internal sealed class ArchiveLaneCommandHandler(LaneArchiveService service)
    : ICommandHandler<ArchiveLaneCommand, LaneContract>
{
    public async ValueTask<LaneContract> Handle(ArchiveLaneCommand command, CancellationToken cancellationToken) =>
        await service.SetArchivedAsync(command.RepositoryId, command.LaneId, true, cancellationToken);
}
