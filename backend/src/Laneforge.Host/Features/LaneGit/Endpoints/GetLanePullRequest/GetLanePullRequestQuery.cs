using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.GetLanePullRequest;

internal sealed record GetLanePullRequestQuery(Guid RepositoryId, string LaneId) : IQuery<LanePullRequestStatusContract>;
