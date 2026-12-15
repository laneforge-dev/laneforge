using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Contracts.Common;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("POST /api/hooks/claude-code/stop and /pending-input for a known observed session")]
public class AppHooksBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private byte[] _stop = [];
    private byte[] _activity = [];

    [GlobalSetup]
    public void Setup()
    {
        _stop = BenchmarkFixtures.Bytes("hooks/claude-stop.json");
        _activity = BenchmarkFixtures.Bytes("hooks/claude-post-tool-use.json");
        _host = OldHost.Start();
        _host.AddObservedClaudeSession("ext-hook", "/repo");
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> Stop() => HookRequests.PostAsync(_host.HookClient, ApiRoutes.Hooks.ClaudeCodeStop, _stop);

    [Benchmark]
    public Task<int> PostToolUse() => HookRequests.PostAsync(_host.HookClient, ApiRoutes.Hooks.ClaudeCodePendingInput, _activity);
}
