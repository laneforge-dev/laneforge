namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneDeletionPreviewContract(
    Guid LaneId,
    string? WorktreePath,
    string? Branch,
    bool CanRemoveWorktree,
    LaneDeletionStatus? Pending,
    IReadOnlyList<LaneDeletionRunContract> Runs);
