using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLaneGitStatus;

internal sealed record GetLaneGitStatusQuery(Guid RepositoryId, string LaneId) : IQuery<LaneGitStatusContract>;
