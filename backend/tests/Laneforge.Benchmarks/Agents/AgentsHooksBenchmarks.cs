using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Server;
using Laneforge.Contracts.Common;

namespace Laneforge.Benchmarks.Agents;

[Scenario(
    "Agents hooks",
    "LiveEndpoints.HandleHookAsync -> ClaudeHooks.Parse/Format",
    85,
    "69/85-a-agents-module",
    "Claude `PermissionRequest` and `PostToolUse` hook bodies (`hooks/claude-permission-request.json`, `hooks/claude-post-tool-use.json`) for a session the app does not know, sent as in-process HTTP to the running server")]
public class AgentsHooksBenchmarks : BenchmarkBase
{
    private ServerBenchmarkWorld _world = null!;
    private byte[] _permission = [];
    private byte[] _activity = [];

    [GlobalSetup]
    public void Setup()
    {
        _permission = BenchmarkFixtures.Bytes("hooks/claude-permission-request.json");
        _activity = BenchmarkFixtures.Bytes("hooks/claude-post-tool-use.json");
        _world = ServerBenchmarkWorld.Start();
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public Task<int> PermissionRequest() => HookRequests.PostAsync(_world.Cli, ApiRoutes.Hooks.For("claude-code", "permission-request"), _permission);

    [Benchmark]
    public Task<int> PostToolUse() => HookRequests.PostAsync(_world.Cli, ApiRoutes.Hooks.For("claude-code", "activity"), _activity);
}
