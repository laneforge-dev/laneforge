using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Discard;

public sealed record DiscardLaneChangesCommand(Guid RepositoryId, Guid LaneId, IReadOnlyList<string> Paths) : ICommand<LaneGitResultContract>;
