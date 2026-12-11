namespace Laneforge.Host.Features.Radar.Endpoints.ArchiveLane;

internal sealed record ArchiveLaneCommand(Guid RepositoryId, string LaneId) : ICommand<LaneContract>;
