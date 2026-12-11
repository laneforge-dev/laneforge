namespace Laneforge.Contracts.Features.LaneDeletions.Models;

public sealed record LaneDeletionPreviewContract(
    string LaneId,
    bool IsMain,
    string? WorktreePath,
    string? Branch,
    bool CanRemoveWorktree,
    bool Pending,
    IReadOnlyList<LaneDeletionRunContract> Runs);
