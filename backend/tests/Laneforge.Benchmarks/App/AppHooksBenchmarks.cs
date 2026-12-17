using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Server;
using Laneforge.Contracts.Common;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "App hooks",
    "ILiveApp.HookAsync -> HandleHookHandler",
    86,
    "69/86-s-sessions-live",
    "Claude `Stop` and `PostToolUse` hook bodies (`hooks/claude-stop.json`, `hooks/claude-post-tool-use.json`) for a known observed session, sent as in-process HTTP to the running server")]
public class AppHooksBenchmarks : BenchmarkBase
{
    private ServerBenchmarkWorld _world = null!;
    private byte[] _stop = [];
    private byte[] _activity = [];

    [GlobalSetup]
    public void Setup()
    {
        _stop = BenchmarkFixtures.Bytes("hooks/claude-stop.json");
        _activity = BenchmarkFixtures.Bytes("hooks/claude-post-tool-use.json");
        _world = ServerBenchmarkWorld.Start();
        _world.AddObservedClaudeSession("ext-hook", "/repo");
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public Task<int> Stop() => HookRequests.PostAsync(_world.Cli, ApiRoutes.Hooks.For("claude-code", "stop"), _stop);

    [Benchmark]
    public Task<int> PostToolUse() => HookRequests.PostAsync(_world.Cli, ApiRoutes.Hooks.For("claude-code", "activity"), _activity);
}
