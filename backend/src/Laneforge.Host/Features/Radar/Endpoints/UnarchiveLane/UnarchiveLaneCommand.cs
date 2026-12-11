namespace Laneforge.Host.Features.Radar.Endpoints.UnarchiveLane;

internal sealed record UnarchiveLaneCommand(Guid RepositoryId, string LaneId) : ICommand<LaneContract>;
