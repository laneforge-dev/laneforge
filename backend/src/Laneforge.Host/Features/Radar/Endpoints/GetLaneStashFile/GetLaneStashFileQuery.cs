using Laneforge.Contracts.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Endpoints.GetLaneStashFile;

internal sealed record GetLaneStashFileQuery(Guid RepositoryId, string LaneId, string Sha, string Path) : IQuery<LaneRevisionFileContract>;
