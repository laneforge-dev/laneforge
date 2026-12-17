using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Status;

public sealed record GetLaneGitStatusQuery(Guid RepositoryId, Guid LaneId) : IQuery<LaneGitStatusContract>;
