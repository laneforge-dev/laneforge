using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Abort;

public sealed record AbortLaneOperationCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneGitResultContract>;
