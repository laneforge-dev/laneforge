using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.UpdateFromBase;

public sealed record UpdateLaneFromBaseCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneGitResultContract>;
