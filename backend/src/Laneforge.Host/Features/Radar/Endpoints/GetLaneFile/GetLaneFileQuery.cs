using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneFile;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneFile;

internal sealed record GetLaneFileQuery(Guid RepositoryId, string LaneId, string Path) : IQuery<GetLaneFileResponse>;
