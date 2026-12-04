using Laneforge.Contracts.Features.Radar.Endpoints.GetLaneDiff;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneDiff;

internal sealed record GetLaneDiffQuery(Guid RepositoryId, string LaneId) : IQuery<GetLaneDiffResponse>;
