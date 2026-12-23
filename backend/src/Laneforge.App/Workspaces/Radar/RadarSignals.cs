using System.Collections.Concurrent;
using Laneforge.App.Jobs;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarSignals(JobTrigger<RadarRefresher> trigger) : IResettableState
{
    private readonly ConcurrentDictionary<Guid, long> _dirty = new();
    private readonly ConcurrentDictionary<Guid, byte> _pending = new();

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _dirty.Clear();
        _pending.Clear();
        return ValueTask.CompletedTask;
    }

    public long DirtyStamp(Guid laneId) => _dirty.TryGetValue(laneId, out var stamp) ? stamp : 0;

    public void Bump(Guid laneId) => _dirty.AddOrUpdate(laneId, 1, static (_, stamp) => stamp + 1);

    public void Request(Guid repositoryId)
    {
        _pending[repositoryId] = 0;
        trigger.Request();
    }

    public IReadOnlyList<Guid> TakePending()
    {
        var taken = new List<Guid>(_pending.Count);
        foreach (var id in _pending.Keys)
        {
            if (_pending.TryRemove(id, out _))
            {
                taken.Add(id);
            }
        }

        return taken;
    }
}
