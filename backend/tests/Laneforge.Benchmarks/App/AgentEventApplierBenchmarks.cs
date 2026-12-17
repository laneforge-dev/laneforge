using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario("Agent event applier", "AgentEventApplier.ApplyAsync in one unit of work + commit", 86, "69/86-s-sessions-live", "a batch of text events for one managed session, applied and committed the way the run loop does (old: one commit per event)")]
public class AgentEventApplierBenchmarks : BenchmarkBase
{
    private SessionBenchmarkWorld _world = null!;
    private Guid _sessionId;
    private AgentEvent[] _events = [];

    [Params(1, 16, 64)]
    public int Events { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _sessionId = _world.AddSession(AgentSessionKindContract.Managed, "ext-applier").Id;
        _events = [.. Enumerable.Range(0, Events).Select(index => (AgentEvent)AgentEvents.Text($"Line {index} of the agent answer."))];
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task ApplyBatch()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var applier = scope.ServiceProvider.GetRequiredService<AgentEventApplier>();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(_sessionId, CancellationToken.None);
        await applier.ApplyAsync(work, session, _events, null, publishEach: true, CancellationToken.None);
        await work.CommitAsync(CancellationToken.None);
    }
}
