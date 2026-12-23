namespace Laneforge.Contracts.Workspaces.Models;

public sealed record OverlapLaneContract(
    Guid LaneId,
    string LaneName,
    FileChangeKindContract ChangeKind,
    bool Committed,
    bool Uncommitted,
    string? LaneBranch = null);
