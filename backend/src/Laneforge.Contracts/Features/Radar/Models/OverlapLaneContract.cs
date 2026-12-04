namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record OverlapLaneContract(
    string LaneId,
    string LaneName,
    FileChangeKindContract ChangeKind,
    bool Committed,
    bool Uncommitted);
