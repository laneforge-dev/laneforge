using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Pull;

public sealed record PullLaneCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneGitResultContract>;
