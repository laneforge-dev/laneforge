using BenchmarkDotNet.Attributes;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.Sessions.Observed;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

public class ObservedIngestionBenchmarks : BenchmarkBase
{
    private const int EventsPerChunk = 64;
    private static readonly DateTimeOffset Recent = new(2025, 12, 31, 23, 59, 0, TimeSpan.Zero);

    private SessionBenchmarkWorld _world = null!;
    private FakeAgent _agent = null!;
    private ObservedSessionHead _head = null!;
    private int _import;

    [Params(16, 256)]
    public int Chunks { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _agent = FakeAgent.Exclusive();
        _world = SessionBenchmarkWorld.Create(_agent);
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [IterationSetup]
    public void QueueLog()
    {
        var externalSessionId = $"ext-{++_import}";
        var source = new ObservedSource($"/logs/{externalSessionId}.jsonl", Chunks * 4096L, Recent);
        _head = new ObservedSessionHead(source, externalSessionId, "/worktrees/lane", "Import", "lane", "hello", Recent);
        _agent.ObservedSessions.AddHead(_head);
        for (var chunk = 0; chunk < Chunks; chunk++)
        {
            var events = new AgentEvent[EventsPerChunk];
            for (var index = 0; index < EventsPerChunk; index++)
            {
                events[index] = AgentEvents.Text($"Chunk {chunk} line {index} of the terminal session.");
            }

            _agent.ObservedSessions.AddChunk(source, new ObservedChunk(
                externalSessionId, "/worktrees/lane", null, null, null, events, chunk == Chunks - 1, false, chunk < Chunks - 1, new ObservedCursor($"c{chunk}")));
        }
    }

    [Benchmark]
    [InvocationCount(1)]
    public async Task FirstImport()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ObservedIngestion>().ImportAsync(_agent.Descriptor.Id, _head, CancellationToken.None);
    }
}
