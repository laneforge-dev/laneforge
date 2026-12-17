using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Push;

public sealed record PushLaneCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneGitResultContract>;
