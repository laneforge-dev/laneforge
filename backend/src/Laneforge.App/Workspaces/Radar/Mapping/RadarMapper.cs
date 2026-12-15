using Laneforge.App.Workspaces.Lanes.Mapping;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar.Mapping;

internal static class RadarMapper
{
    public static RadarSnapshotContract ToContract(RadarSnapshot snapshot, DateTimeOffset analyzedAt)
    {
        var lanes = new LaneContract[snapshot.Lanes.Count];
        for (var index = 0; index < lanes.Length; index++)
        {
            var lane = snapshot.Lanes[index];
            lanes[index] = LaneMapper.ToContract(lane.Lane, lane.Changes, lane.DeletionPending);
        }

        var overlaps = new OverlapContract[snapshot.Overlaps.Count];
        for (var index = 0; index < overlaps.Length; index++)
        {
            overlaps[index] = ToContract(snapshot.Overlaps[index], snapshot.Lanes);
        }

        return new RadarSnapshotContract(snapshot.RepositoryId, snapshot.BaseBranch, snapshot.BaseCommit, analyzedAt, lanes, overlaps, snapshot.Error);
    }

    public static RadarSnapshotContract Empty(Guid repositoryId, string baseBranch, DateTimeOffset analyzedAt) =>
        new(repositoryId, baseBranch, "", analyzedAt, [], [], null);

    private static OverlapContract ToContract(RadarOverlap overlap, IReadOnlyList<RadarLane> lanes)
    {
        var overlapLanes = new OverlapLaneContract[overlap.Lanes.Count];
        for (var index = 0; index < overlapLanes.Length; index++)
        {
            var lane = overlap.Lanes[index];
            var laneId = Guid.ParseExact(lane.Key, "N");
            overlapLanes[index] = new OverlapLaneContract(laneId, NameOf(lanes, laneId), LaneMapper.ToContract(lane.Kind), lane.Committed, lane.Uncommitted);
        }

        return new OverlapContract(
            overlap.Path,
            overlapLanes,
            overlap.Risk == RadarOverlapRisk.High ? OverlapRiskContract.High : OverlapRiskContract.Low,
            overlap.Summary);
    }

    private static string NameOf(IReadOnlyList<RadarLane> lanes, Guid laneId)
    {
        foreach (var lane in lanes)
        {
            if (lane.Lane.Id == laneId)
            {
                return lane.Lane.Name;
            }
        }

        return "";
    }
}
