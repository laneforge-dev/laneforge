using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneCommitFile;

internal sealed record GetLaneCommitFileQuery(Guid RepositoryId, string LaneId, string Sha, string Path) : IQuery<LaneRevisionFileContract>;
