using System.Collections.Concurrent;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Workspaces.Lanes.Merged;

[SingletonService]
internal sealed class LaneMergeObservations : IResettableState
{
    private readonly ConcurrentDictionary<Guid, MergedLane> _observed = new();

    public void Add(MergedLane lane) => _observed.TryAdd(lane.LaneId, lane);

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _observed.Clear();
        return ValueTask.CompletedTask;
    }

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
