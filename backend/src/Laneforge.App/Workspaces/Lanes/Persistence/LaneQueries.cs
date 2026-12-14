using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Workspaces.Lanes.Persistence;

internal static class LaneQueries
{
    public static IQueryable<LaneRecord> Active(this IQueryable<LaneRecord> lanes) =>
        lanes.Where(lane => lane.Status == LaneStatus.Ready);
}
