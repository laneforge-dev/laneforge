using Laneforge.App.Abstraction.Workspaces;
using Laneforge.App.Metrics;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Testing;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService]
internal sealed class RadarWatcher(
    RadarSignals signals,
    IRadarLaneWatchFactory factory,
    IOptions<RadarOptions> options,
    IPathRules paths,
    TimeProvider time) : IDisposable, IResettableState
{
    private readonly Lock _starting = new();
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, ActiveRadarWatch> _watches = new();
    private readonly HashSet<Guid> _suspended = new();
    private readonly Dictionary<Guid, ITimer> _debounces = new();
    private bool _disposed;

    public async Task SyncAsync(Guid repositoryId, IReadOnlyList<WatchedLane> lanes, CancellationToken cancellationToken)
    {
        if (!options.Value.WatchFileSystem)
        {
            return;
        }

        var missing = RemoveStaleAndFindMissing(repositoryId, lanes);
        missing.RemoveAll(static lane => !Directory.Exists(lane.Path));
        if (missing.Count > 0)
        {
            await Task.Factory.StartNew(() => StartAll(missing, cancellationToken), cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
    }

    public void Suspend(Guid laneId)
    {
        lock (_starting)
        {
            lock (_lock)
            {
                _suspended.Add(laneId);
                RemoveWatch(laneId);
            }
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
            foreach (var active in _watches.Values)
            {
                if (active.Lane.RepositoryId == repositoryId)
                {
                    lanes.Add(active.Lane.LaneId);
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

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            foreach (var active in _watches.Values)
            {
                active.Watch.Dispose();
            }

            foreach (var timer in _debounces.Values)
            {
                timer.Dispose();
            }

            _watches.Clear();
            _debounces.Clear();
            _suspended.Clear();
        }

        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
            foreach (var active in _watches.Values)
            {
                active.Watch.Dispose();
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

    private List<WatchedLane> RemoveStaleAndFindMissing(Guid repositoryId, IReadOnlyList<WatchedLane> lanes)
    {
        var missing = new List<WatchedLane>();
        lock (_lock)
        {
            if (_disposed)
            {
                return missing;
            }

            var stale = new List<Guid>();
            foreach (var active in _watches.Values)
            {
                if (active.Lane.RepositoryId == repositoryId && !Contains(lanes, active.Lane))
                {
                    stale.Add(active.Lane.LaneId);
                }
            }

            foreach (var laneId in stale)
            {
                RemoveWatch(laneId);
            }

            foreach (var lane in lanes)
            {
                if (MayStart(lane.LaneId))
                {
                    missing.Add(lane);
                }
            }
        }

        return missing;
    }

    private void StartAll(List<WatchedLane> lanes, CancellationToken cancellationToken)
    {
        foreach (var lane in lanes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            lock (_starting)
            {
                Start(lane);
            }
        }
    }

    private void Start(WatchedLane lane)
    {
        lock (_lock)
        {
            if (!MayStart(lane.LaneId))
            {
                return;
            }
        }

        if (!Directory.Exists(lane.Path))
        {
            return;
        }

        var watch = factory.Start(lane, OnChanged, OnOverflow, OnGitChanged);
        lock (_lock)
        {
            if (MayStart(lane.LaneId))
            {
                _watches[lane.LaneId] = new ActiveRadarWatch(lane, watch);
                return;
            }
        }

        watch.Dispose();
    }

    private bool MayStart(Guid laneId) => !_disposed && !_watches.ContainsKey(laneId) && !_suspended.Contains(laneId);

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

    private void OnGitChanged(WatchedLane lane)
    {
        AppMetrics.RecordWatcherEvent(kept: true);
        signals.Bump(lane.LaneId);
        Schedule(lane.RepositoryId);
    }

    private void OnOverflow(WatchedLane lane)
    {
        lock (_lock)
        {
            foreach (var active in _watches.Values)
            {
                if (active.Lane.RepositoryId == lane.RepositoryId)
                {
                    signals.Bump(active.Lane.LaneId);
                }
            }
        }

        Schedule(lane.RepositoryId);
    }

    private bool IsInOtherLane(WatchedLane lane, string fullPath)
    {
        lock (_lock)
        {
            foreach (var active in _watches.Values)
            {
                if (active.Lane.LaneId != lane.LaneId
                    && active.Lane.RepositoryId == lane.RepositoryId
                    && active.Lane.Path.Length > lane.Path.Length
                    && paths.IsSameOrUnder(fullPath, active.Lane.Path))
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
        if (_watches.Remove(laneId, out var active))
        {
            active.Watch.Dispose();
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
