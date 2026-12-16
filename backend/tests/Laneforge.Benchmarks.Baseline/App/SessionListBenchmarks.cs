using BenchmarkDotNet.Attributes;
using Laneforge.Benchmarks.Baseline.Server;
using Laneforge.Core.Store.Models;
using Laneforge.Host.Features.Agents.Endpoints.GetAgents;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("GetAgentsQueryHandler (via IMediator): AgentSessions.ListVisibleAsync loads every session newest first and maps all of them")]
public class SessionListBenchmarks : BenchmarkBase
{
    private const int ChunkSize = 5_000;
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private OldHost _host = null!;

    [Params(1_000, 10_000, 50_000)]
    public int Sessions { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _host = OldHost.Start();
        var repository = _host.AddRepository(Path.Combine(_host.RootPath, "repo"));
        for (var first = 0; first < Sessions; first += ChunkSize)
        {
            var from = first;
            _host.Commit(database =>
            {
                for (var index = from; index < Math.Min(from + ChunkSize, Sessions); index++)
                {
                    var updatedAt = Start.AddSeconds(index);
                    database.AgentSessions.Add(new AgentSession(
                        Guid.NewGuid(),
                        AgentSessionKind.Managed,
                        AgentVendor.ClaudeCode,
                        repository.Id,
                        null,
                        $"ext-{index}",
                        repository.Path,
                        null,
                        AgentSessionStatus.Idle,
                        $"Session {index}",
                        null,
                        updatedAt,
                        updatedAt)
                    {
                        ArchivedAt = index % 10 == 0 ? updatedAt : null
                    });
                }
            });
        }
    }

    [GlobalCleanup]
    public void Cleanup() => _host.Dispose();

    [Benchmark]
    public Task<int> FirstPage() =>
        _host.InScopeAsync(async services =>
        {
            var sessions = await services.GetRequiredService<IMediator>().Send(new GetAgentsQuery(), CancellationToken.None);
            return sessions.Count;
        });
}
