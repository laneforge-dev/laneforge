namespace Laneforge.Host.Features.LaneDeletions.Models;

internal sealed record LaneDeletionTarget(
    StoredRepository Repository,
    string LaneId,
    bool IsMain,
    string? WorktreePath,
    string? Branch,
    IReadOnlyList<AgentSession> Runs)
{
    public bool CanRemoveWorktree => !IsMain && (WorktreePath is not null || Branch is not null);
}
