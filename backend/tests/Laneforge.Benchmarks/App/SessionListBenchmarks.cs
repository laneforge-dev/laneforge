using BenchmarkDotNet.Attributes;
using Laneforge.App.Sessions.List;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[Scenario(
    "Session list",
    "GetSessionsHandler (via IMediator): keyset page of 100 on ix_agent_sessions_updated_at (old: GetAgentsQueryHandler, every visible session newest first)",
    91,
    "69/91-z2-performance",
    "the first page of the session list with 1,000 / 10,000 / 50,000 sessions in the store, 10% archived")]
public class SessionListBenchmarks : BenchmarkBase
{
    private const int ChunkSize = 5_000;
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private SessionBenchmarkWorld _world = null!;

    [Params(1_000, 10_000, 50_000)]
    public int Sessions { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        for (var first = 0; first < Sessions; first += ChunkSize)
        {
            var from = first;
            _world.CommitAsync(work =>
            {
                for (var index = from; index < Math.Min(from + ChunkSize, Sessions); index++)
                {
                    work.Store.AgentSessions.Add(NewSession(index));
                }
            }).GetAwaiter().GetResult();
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task<int> FirstPage()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        var response = await scope.ServiceProvider.GetRequiredService<IMediator>()
            .Send(new GetSessionsQuery(null, false, null, GetSessionsQuery.DefaultTake), CancellationToken.None);
        return response.Sessions.Count;
    }

    private AgentSessionRecord NewSession(int index)
    {
        var updatedAt = Start.AddSeconds(index);
        return new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Managed,
            AgentId = _world.Agent.Descriptor.Id,
            RepositoryId = _world.RepositoryId,
            LaneId = _world.LaneId,
            ExternalSessionId = $"ext-{index}",
            Cwd = "/worktrees/lane",
            Status = AgentSessionStatusContract.Idle,
            Title = $"Session {index}",
            CreatedAt = updatedAt,
            UpdatedAt = updatedAt,
            ArchivedAt = index % 10 == 0 ? updatedAt : null
        };
    }
}
