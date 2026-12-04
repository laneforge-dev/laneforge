namespace Laneforge.Host.Features.Radar.Endpoints.GetLanes;

internal sealed record GetLanesQuery(Guid RepositoryId) : IQuery<IReadOnlyList<LaneContract>>;
