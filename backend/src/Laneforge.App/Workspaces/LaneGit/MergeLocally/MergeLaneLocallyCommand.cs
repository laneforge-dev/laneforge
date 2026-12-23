using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.MergeLocally;

public sealed record MergeLaneLocallyCommand(Guid RepositoryId, Guid LaneId) : ICommand<LaneGitResultContract>;
