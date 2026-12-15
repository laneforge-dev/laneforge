using System.Reflection;
using BenchmarkDotNet.Attributes;
using Laneforge.Host.Features.Radar.Options;
using Laneforge.Host.Features.Radar.Services;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("RadarRepositoryWatch.OnFileSystemEvent -> IgnoredSegments + LaneContentCache.InvalidatePath")]
public class RadarWatcherIgnoreBenchmarks : BenchmarkBase
{
    private const string Root = "/Users/dev/worktrees/lane";

    private RadarRepositoryWatch _watch = null!;
    private Action<object, FileSystemEventArgs> _onEvent = null!;
    private FileSystemEventArgs[] _events = [];

    [GlobalSetup]
    public void Setup()
    {
        _events = [.. BenchmarkFixtures.Text("radar/watcher-paths.txt")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(path => new FileSystemEventArgs(WatcherChangeTypes.Changed, Root, path))];
        var options = Options.Create(new RadarOptions());
        var cache = new LaneContentCache(options);
        _watch = new RadarRepositoryWatch(Guid.NewGuid(), options.Value.WatchDebounce, _ => { }, cache.InvalidatePath);
        var method = typeof(RadarRepositoryWatch).GetMethod("OnFileSystemEvent", BindingFlags.Instance | BindingFlags.NonPublic)!;
        _onEvent = method.CreateDelegate<Action<object, FileSystemEventArgs>>(_watch);
    }

    [GlobalCleanup]
    public void Cleanup() => _watch.Dispose();

    [Benchmark]
    public int HandleEvents()
    {
        foreach (var eventArgs in _events)
        {
            _onEvent(this, eventArgs);
        }

        return _events.Length;
    }
}
