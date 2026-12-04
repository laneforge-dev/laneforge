namespace Laneforge.Host.Features.Radar.Models;

internal sealed record ResolvedRadarLane(StoredRepository Repository, RadarSnapshotContract Snapshot, LaneContract Lane);
