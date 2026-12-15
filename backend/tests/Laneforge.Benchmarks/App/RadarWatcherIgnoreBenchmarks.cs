using System.Reflection;
using BenchmarkDotNet.Attributes;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Radar watcher ignore filter",
    "RadarWatcher.OnChanged -> RadarWatcher.IsIgnored",
    87,
    "69/87-w-workspaces",
    "10,000 file-system change paths under one lane worktree (`radar/watcher-paths.txt`: source files, `.git/objects`, `.git/logs`, `.git/index`, `node_modules`, `bin`, `obj`, docs), each passed through the watcher's change handler")]
public class RadarWatcherIgnoreBenchmarks : BenchmarkBase
{
    private const string Root = "/Users/dev/worktrees/lane";

    private AppHarness _harness = null!;
    private Action<WatchedLane, string> _onChanged = null!;
    private WatchedLane _lane;
    private string[] _paths = [];

    [GlobalSetup]
    public void Setup()
    {
        _paths = [.. BenchmarkFixtures.Text("radar/watcher-paths.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(path => $"{Root}/{path}")];
        _harness = AppHarness.Create().WithConfiguration("Laneforge:App:Radar:WatchFileSystem", "false").Build();
        _harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        var watcher = _harness.Services.GetRequiredService<RadarWatcher>();
        var method = typeof(RadarWatcher).GetMethod("OnChanged", BindingFlags.Instance | BindingFlags.NonPublic)!;
        _onChanged = method.CreateDelegate<Action<WatchedLane, string>>(watcher);
        _lane = new WatchedLane(Guid.NewGuid(), Guid.NewGuid(), Root);
    }

    [GlobalCleanup]
    public void Cleanup() => _harness.DisposeAsync().AsTask().GetAwaiter().GetResult();

    [Benchmark]
    public int HandleEvents()
    {
        foreach (var path in _paths)
        {
            _onChanged(_lane, path);
        }

        return _paths.Length;
    }
}
