using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Get;

public sealed record GetLanePullRequestQuery(Guid RepositoryId, Guid LaneId) : IQuery<LanePullRequestStatusContract>;
