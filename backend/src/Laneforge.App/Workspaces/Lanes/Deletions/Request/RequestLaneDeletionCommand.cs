using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Request;

public sealed record RequestLaneDeletionCommand(Guid RepositoryId, Guid LaneId, LaneDeletionMode Mode, bool RemoveWorktree, bool RemoveAgentFiles) : ICommand<LaneDeletionResultContract>;
