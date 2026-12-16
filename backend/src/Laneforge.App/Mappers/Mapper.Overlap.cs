using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static OverlapContract Map(RadarOverlap overlap, IReadOnlyList<RadarLane> lanes)
    {
        var overlapLanes = new OverlapLaneContract[overlap.Lanes.Count];
        for (var index = 0; index < overlapLanes.Length; index++)
        {
            var lane = overlap.Lanes[index];
            var laneId = Guid.ParseExact(lane.Key, "N");
            overlapLanes[index] = new OverlapLaneContract(laneId, LaneName(lanes, laneId), Map(lane.Kind), lane.Committed, lane.Uncommitted);
        }

        return new OverlapContract(
            overlap.Path,
            overlapLanes,
            overlap.Risk == RadarOverlapRisk.High ? OverlapRiskContract.High : OverlapRiskContract.Low,
            Map(overlap.Summary));
    }

    private static string LaneName(IReadOnlyList<RadarLane> lanes, Guid laneId)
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
