namespace Laneforge.Host.Features.Radar.Services;

internal sealed class RadarRepositoryWatch : IDisposable
{
    private static readonly string[] IgnoredSegments =
    [
        $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}objects",
        $"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}logs"
    ];

    private readonly Lock _lock = new();
    private readonly Dictionary<string, FileSystemWatcher> _watchers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _suspensions = new(StringComparer.Ordinal);
    private readonly TimeSpan _debounce;
    private readonly Timer _debounceTimer;
    private readonly Action<string, bool> _onPathChanged;
    private bool _disposed;

    public RadarRepositoryWatch(Guid repositoryId, TimeSpan debounce, Action<Guid> onChanged, Action<string, bool> onPathChanged)
    {
        _debounce = debounce;
        _onPathChanged = onPathChanged;
        _debounceTimer = new Timer(_ => onChanged(repositoryId), null, Timeout.Infinite, Timeout.Infinite);
    }

    public IReadOnlyCollection<string> WatchedPaths
    {
        get
        {
            lock (_lock)
            {
                return [.. _watchers.Keys];
            }
        }
    }

    public void Sync(IReadOnlyCollection<string> paths)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            foreach (var stalePath in _watchers.Keys.Except(paths, StringComparer.Ordinal).ToArray())
            {
                _watchers[stalePath].Dispose();
                _watchers.Remove(stalePath);
            }

            foreach (var newPath in paths.Where(path =>
                         !_watchers.ContainsKey(path) && !_suspensions.ContainsKey(path) && Directory.Exists(path)))
            {
                _watchers[newPath] = CreateWatcher(newPath);
            }
        }
    }

    public IDisposable Suspend(string path)
    {
        lock (_lock)
        {
            _suspensions[path] = _suspensions.GetValueOrDefault(path) + 1;
            if (_watchers.Remove(path, out var watcher))
            {
                watcher.Dispose();
            }
        }

        return new Suspension(this, path);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _disposed = true;
            foreach (var watcher in _watchers.Values)
            {
                watcher.Dispose();
            }

            _watchers.Clear();
            _debounceTimer.Dispose();
        }
    }

    private void Resume(string path)
    {
        lock (_lock)
        {
            if (_suspensions[path] == 1)
            {
                _suspensions.Remove(path);
            }
            else
            {
                _suspensions[path]--;
            }
        }
    }

    private FileSystemWatcher CreateWatcher(string path)
    {
        var watcher = new FileSystemWatcher(path)
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName
                           | NotifyFilters.DirectoryName
                           | NotifyFilters.LastWrite
                           | NotifyFilters.Size
        };
        watcher.Changed += OnFileSystemEvent;
        watcher.Created += OnFileSystemEvent;
        watcher.Deleted += OnFileSystemEvent;
        watcher.Renamed += OnFileSystemEvent;
        watcher.Error += (_, _) =>
        {
            _onPathChanged(path, true);
            Schedule();
        };
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    private void OnFileSystemEvent(object sender, FileSystemEventArgs eventArgs)
    {
        if (IgnoredSegments.Any(segment => eventArgs.FullPath.Contains(segment, StringComparison.Ordinal)))
        {
            return;
        }

        var includeChildren = eventArgs.ChangeType is WatcherChangeTypes.Deleted or WatcherChangeTypes.Renamed;
        _onPathChanged(eventArgs.FullPath, includeChildren);
        if (eventArgs is RenamedEventArgs renamed)
        {
            _onPathChanged(renamed.OldFullPath, true);
        }

        Schedule();
    }

    private void Schedule()
    {
        lock (_lock)
        {
            if (!_disposed)
            {
                _debounceTimer.Change(_debounce, Timeout.InfiniteTimeSpan);
            }
        }
    }

    private sealed class Suspension(RadarRepositoryWatch watch, string path) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                watch.Resume(path);
            }
        }
    }
}
