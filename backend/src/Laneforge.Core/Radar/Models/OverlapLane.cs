namespace Laneforge.Core.Radar.Models;

internal sealed record OverlapLane(
    string LaneId,
    string LaneName,
    FileChangeKind ChangeKind,
    bool Committed,
    bool Uncommitted);
