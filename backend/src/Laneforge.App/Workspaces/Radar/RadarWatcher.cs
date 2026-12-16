using Laneforge.App.Metrics;
using Laneforge.Common.Abstraction.Paths;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarWatcher(RadarSignals signals, IOptions<RadarOptions> options, IPathRules paths, TimeProvider time) : IDisposable
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, RadarLaneWatch> _watches = new();
    private readonly HashSet<Guid> _suspended = new();
    private readonly Dictionary<Guid, ITimer> _debounces = new();
    private bool _disposed;

    public void Sync(Guid repositoryId, IReadOnlyList<WatchedLane> lanes)
    {
        if (!options.Value.WatchFileSystem)
        {
            return;
        }

        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            var stale = new List<Guid>();
            foreach (var watch in _watches.Values)
            {
                if (watch.Lane.RepositoryId == repositoryId && !Contains(lanes, watch.Lane))
                {
                    stale.Add(watch.Lane.LaneId);
                }
            }

            foreach (var laneId in stale)
            {
                RemoveWatch(laneId);
            }

            foreach (var lane in lanes)
            {
                if (!_watches.ContainsKey(lane.LaneId) && !_suspended.Contains(lane.LaneId) && Directory.Exists(lane.Path))
                {
                    _watches[lane.LaneId] = new RadarLaneWatch(lane, options.Value.WatcherBufferSize, OnChanged, OnOverflow);
                }
            }
        }
    }

    public void Suspend(Guid laneId)
    {
        lock (_lock)
        {
            _suspended.Add(laneId);
            RemoveWatch(laneId);
        }
    }

    public void Forget(Guid laneId)
    {
        lock (_lock)
        {
            _suspended.Remove(laneId);
            RemoveWatch(laneId);
        }
    }

    public void Unwatch(Guid repositoryId)
    {
        lock (_lock)
        {
            var lanes = new List<Guid>();
            foreach (var watch in _watches.Values)
            {
                if (watch.Lane.RepositoryId == repositoryId)
                {
                    lanes.Add(watch.Lane.LaneId);
                }
            }

            foreach (var laneId in lanes)
            {
                RemoveWatch(laneId);
            }

            if (_debounces.Remove(repositoryId, out var timer))
            {
                timer.Dispose();
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
            foreach (var watch in _watches.Values)
            {
                watch.Dispose();
            }

            foreach (var timer in _debounces.Values)
            {
                timer.Dispose();
            }

            _watches.Clear();
            _debounces.Clear();
        }
    }

    internal static bool IsIgnored(ReadOnlySpan<char> relativePath)
    {
        var afterGit = false;
        while (!relativePath.IsEmpty)
        {
            var end = relativePath.IndexOfAny('/', '\\');
            var segment = end < 0 ? relativePath : relativePath[..end];
            if (afterGit && segment is "objects" or "logs")
            {
                return true;
            }

            if (segment is "node_modules" or "bin" or "obj" or "target" or "dist")
            {
                return true;
            }

            afterGit = segment is ".git";
            relativePath = end < 0 ? [] : relativePath[(end + 1)..];
        }

        return false;
    }

    private void OnChanged(WatchedLane lane, string fullPath)
    {
        var relative = paths.RelativeChildPath(fullPath, lane.Path);
        if (relative is null || IsIgnored(relative) || IsInOtherLane(lane, fullPath))
        {
            AppMetrics.RecordWatcherEvent(kept: false);
            return;
        }

        AppMetrics.RecordWatcherEvent(kept: true);
        signals.Bump(lane.LaneId);
        Schedule(lane.RepositoryId);
    }

    private void OnOverflow(WatchedLane lane)
    {
        lock (_lock)
        {
            foreach (var watch in _watches.Values)
            {
                if (watch.Lane.RepositoryId == lane.RepositoryId)
                {
                    signals.Bump(watch.Lane.LaneId);
                }
            }
        }

        Schedule(lane.RepositoryId);
    }

    private bool IsInOtherLane(WatchedLane lane, string fullPath)
    {
        lock (_lock)
        {
            foreach (var watch in _watches.Values)
            {
                if (watch.Lane.LaneId != lane.LaneId
                    && watch.Lane.RepositoryId == lane.RepositoryId
                    && watch.Lane.Path.Length > lane.Path.Length
                    && paths.IsSameOrUnder(fullPath, watch.Lane.Path))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void Schedule(Guid repositoryId)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            if (!_debounces.TryGetValue(repositoryId, out var timer))
            {
                timer = time.CreateTimer(static state => ((RadarWatcherRequest)state!).Fire(), new RadarWatcherRequest(signals, repositoryId), Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                _debounces[repositoryId] = timer;
            }

            timer.Change(options.Value.WatchDebounce, Timeout.InfiniteTimeSpan);
        }
    }

    private void RemoveWatch(Guid laneId)
    {
        if (_watches.Remove(laneId, out var watch))
        {
            watch.Dispose();
        }
    }

    private static bool Contains(IReadOnlyList<WatchedLane> lanes, WatchedLane lane)
    {
        foreach (var candidate in lanes)
        {
            if (candidate == lane)
            {
                return true;
            }
        }

        return false;
    }
}
