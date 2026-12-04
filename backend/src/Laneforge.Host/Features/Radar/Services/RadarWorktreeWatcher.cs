using System.Collections.Concurrent;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Abstraction.Radar;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed class RadarWorktreeWatcher(
    RadarRefreshRequests refreshRequests,
    ILaneContentCache contentCache,
    IOptions<RadarOptions> options)
    : IDisposable
{
    private readonly ConcurrentDictionary<Guid, RadarRepositoryWatch> _watches = new();

    public IReadOnlyCollection<string> GetWatchedPaths(Guid repositoryId) =>
        _watches.TryGetValue(repositoryId, out var watch) ? watch.WatchedPaths : [];

    public void Watch(Guid repositoryId, IReadOnlyCollection<string> paths)
    {
        if (options.Value.WatchFileSystem)
        {
            GetOrAddWatch(repositoryId).Sync(paths);
        }
    }

    public IDisposable Suspend(Guid repositoryId, string path) =>
        options.Value.WatchFileSystem ? GetOrAddWatch(repositoryId).Suspend(path) : NoSuspension.Instance;

    public void Unwatch(Guid repositoryId)
    {
        if (_watches.TryRemove(repositoryId, out var watch))
        {
            watch.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var watch in _watches.Values)
        {
            watch.Dispose();
        }

        _watches.Clear();
    }

    private RadarRepositoryWatch GetOrAddWatch(Guid repositoryId) =>
        _watches.GetOrAdd(
            repositoryId,
            id => new RadarRepositoryWatch(
                id,
                options.Value.WatchDebounce,
                refreshRequests.Request,
                contentCache.InvalidatePath));

    private sealed class NoSuspension : IDisposable
    {
        public static readonly NoSuspension Instance = new();

        public void Dispose()
        {
        }
    }
}
