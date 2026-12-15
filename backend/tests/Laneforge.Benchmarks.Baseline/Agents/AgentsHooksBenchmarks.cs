using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Contracts.Common;

namespace Laneforge.Benchmarks.Baseline.Agents;

[Scenario("POST /api/hooks/claude-code/pending-input -> ClaudePendingInputHooks.HandleAsync")]
public class AgentsHooksBenchmarks : BenchmarkBase
{
    private OldHost _host = null!;
    private byte[] _permission = [];
    private byte[] _activity = [];

    [GlobalSetup]
    public void Setup()
    {
        _permission = BenchmarkFixtures.Bytes("hooks/claude-permission-request.json");
        _activity = BenchmarkFixtures.Bytes("hooks/claude-post-tool-use.json");
        _host = OldHost.Start();
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> PermissionRequest() => HookRequests.PostAsync(_host.HookClient, ApiRoutes.Hooks.ClaudeCodePendingInput, _permission);

    [Benchmark]
    public Task<int> PostToolUse() => HookRequests.PostAsync(_host.HookClient, ApiRoutes.Hooks.ClaudeCodePendingInput, _activity);
}
