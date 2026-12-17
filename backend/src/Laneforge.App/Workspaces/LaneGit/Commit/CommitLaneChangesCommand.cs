using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.Commit;

public sealed record CommitLaneChangesCommand(Guid RepositoryId, Guid LaneId, string Message, IReadOnlyList<string> Paths) : ICommand<LaneGitResultContract>;
