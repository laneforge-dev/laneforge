using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

internal sealed record LaneDeletionPlan(
    LaneRecord Lane,
    RepositoryRecord Repository,
    LaneDeletionRecord? Deletion,
    bool CanRemoveWorktree,
    IReadOnlyList<LaneDeletionRunPlan> Runs);
