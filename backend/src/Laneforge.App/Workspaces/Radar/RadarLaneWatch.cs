namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarLaneWatch : IDisposable
{
    private readonly FileSystemWatcher _watcher;

    public RadarLaneWatch(WatchedLane lane, int bufferSize, Action<WatchedLane, string> changed, Action<WatchedLane> overflowed)
    {
        Lane = lane;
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
    }

    public WatchedLane Lane { get; }

    public void Dispose() => _watcher.Dispose();
}
