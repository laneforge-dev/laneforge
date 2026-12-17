using Laneforge.App.Workspaces.Radar;

namespace Laneforge.App.Costs.Insights;

[SingletonService]
internal sealed class CostLaneOverlaps(RadarState radar)
{
    public IReadOnlyList<CostLaneOverlap> For(IReadOnlyCollection<Guid> repositoryIds)
    {
        List<CostLaneOverlap> overlaps = [];
        foreach (var repositoryId in repositoryIds)
        {
            if (radar.Find(repositoryId) is not { Overlaps.Count: > 0 } snapshot)
            {
                continue;
            }

            var lanes = new Dictionary<string, RadarLane>(snapshot.Lanes.Count, StringComparer.Ordinal);
            foreach (var lane in snapshot.Lanes)
            {
                lanes[RadarLaneKey(lane)] = lane;
            }

            var groups = new Dictionary<CostLaneOverlapKey, int>();
            foreach (var overlap in snapshot.Overlaps)
            {
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var lane in overlap.Lanes)
                {
                    keys.Add(lane.Key);
                }

                var key = new CostLaneOverlapKey([.. keys]);
                groups[key] = groups.GetValueOrDefault(key) + 1;
            }

            foreach (var (key, files) in groups)
            {
                List<string> names = [];
                List<string> paths = [];
                foreach (var laneKey in key.LaneKeys)
                {
                    if (!lanes.TryGetValue(laneKey, out var lane))
                    {
                        continue;
                    }

                    names.Add(lane.Lane.Name);
                    if (lane.Lane.WorktreePath is { } path)
                    {
                        paths.Add(path);
                    }
                }

                overlaps.Add(new CostLaneOverlap(repositoryId, names, paths, files));
            }
        }

        return overlaps;
    }

    public static string RadarLaneKey(RadarLane lane) => lane.Lane.Id.ToString("N");
}
