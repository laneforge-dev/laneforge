using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Live;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

public class HookBenchmarks : BenchmarkBase
{
    private static readonly byte[] Payload = """{"session_id":"ext-hook","hook_event_name":"Stop","stop_hook_active":true}"""u8.ToArray();

    private SessionBenchmarkWorld _world = null!;
    private FakeAgent _agent = null!;
    private ILiveApp _live = null!;

    [GlobalSetup]
    public void Setup()
    {
        _agent = FakeAgent.Exclusive();
        _agent.Hooks.OnParse(AgentHookKind.Stop, new TurnStoppedHookRequest("ext-hook", null, true, ReadOnlyMemory<byte>.Empty));
        _agent.Hooks.OnParse(AgentHookKind.PreToolUse, new NoticeClosedHookRequest("ext-hook", null, "notice-1", ReadOnlyMemory<byte>.Empty));
        _world = SessionBenchmarkWorld.Create(_agent);
        _world.AddSession(AgentSessionKindContract.Observed, "ext-hook");
        _live = _world.Harness.Services.GetRequiredService<ILiveApp>();
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task<HookReplyStatus> TurnStopped()
    {
        var reply = await _live.HookAsync(_agent.Descriptor.Id, AgentHookKind.Stop, Payload, CancellationToken.None);
        reply.Body?.Dispose();
        return reply.Status;
    }

    [Benchmark]
    public async Task<HookReplyStatus> NoticeClosed()
    {
        var reply = await _live.HookAsync(_agent.Descriptor.Id, AgentHookKind.PreToolUse, Payload, CancellationToken.None);
        reply.Body?.Dispose();
        return reply.Status;
    }
}
