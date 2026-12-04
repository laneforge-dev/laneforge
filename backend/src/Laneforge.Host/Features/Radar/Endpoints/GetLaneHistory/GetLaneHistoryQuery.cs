using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneHistory;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneHistory;

internal sealed record GetLaneHistoryQuery(Guid RepositoryId, string LaneId) : IQuery<GetLaneHistoryResponse>;
