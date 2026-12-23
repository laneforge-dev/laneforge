namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarLaneWatch : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly FileSystemWatcher? _gitWatcher;

    public RadarLaneWatch(WatchedLane lane, int bufferSize, Action<WatchedLane, string> changed, Action<WatchedLane> overflowed, Action<WatchedLane> gitChanged)
    {
        _watcher = new FileSystemWatcher(lane.Path)
        {
            IncludeSubdirectories = true,
            InternalBufferSize = bufferSize,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
        };
        _watcher.Changed += (_, change) => changed(lane, change.FullPath);
        _watcher.Created += (_, change) => changed(lane, change.FullPath);
        _watcher.Deleted += (_, change) => changed(lane, change.FullPath);
        _watcher.Renamed += (_, change) => changed(lane, change.FullPath);
        _watcher.Error += (_, _) => overflowed(lane);
        _watcher.EnableRaisingEvents = true;

        if (LaneGitDirectory.Find(lane.Path) is { } gitDirectory)
        {
            _gitWatcher = new FileSystemWatcher(gitDirectory)
            {
                IncludeSubdirectories = true,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size
            };
            FileSystemEventHandler onGit = (_, change) =>
            {
                if (LaneGitDirectory.TracksHead(change.Name))
                {
                    gitChanged(lane);
                }
            };
            _gitWatcher.Changed += onGit;
            _gitWatcher.Created += onGit;
            _gitWatcher.Deleted += onGit;
            _gitWatcher.Renamed += (_, change) =>
            {
                if (LaneGitDirectory.TracksHead(change.Name) || LaneGitDirectory.TracksHead(change.OldName))
                {
                    gitChanged(lane);
                }
            };
            _gitWatcher.Error += (_, _) => overflowed(lane);
            _gitWatcher.EnableRaisingEvents = true;
        }
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _gitWatcher?.Dispose();
    }
}
