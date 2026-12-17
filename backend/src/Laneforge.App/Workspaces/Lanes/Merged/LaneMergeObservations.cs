using System.Collections.Concurrent;

namespace Laneforge.App.Workspaces.Lanes.Merged;

[SingletonService]
internal sealed class LaneMergeObservations
{
    private readonly ConcurrentDictionary<Guid, MergedLane> _observed = new();

    public void Add(MergedLane lane) => _observed.TryAdd(lane.LaneId, lane);

    public IReadOnlyList<MergedLane> Drain()
    {
        var drained = new List<MergedLane>(_observed.Count);
        foreach (var laneId in _observed.Keys)
        {
            if (_observed.TryRemove(laneId, out var lane))
            {
                drained.Add(lane);
            }
        }

        return drained;
    }
}
