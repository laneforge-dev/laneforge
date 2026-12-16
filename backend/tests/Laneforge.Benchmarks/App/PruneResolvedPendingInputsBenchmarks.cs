using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.PendingInputs.Models;
using Laneforge.App.Sessions.PendingInputs.Prune;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

[NewInIssue(91)]
[Scenario(
    "Prune resolved pending inputs",
    "PruneResolvedPendingInputs.RunAsync: batches of 500 rows on ix_resolved_pending_inputs_resolved_at, one commit per batch",
    91,
    "69/91-z2-performance",
    "10,000 resolved pending inputs older than 30 days and 1,000 newer ones that stay")]
public class PruneResolvedPendingInputsBenchmarks : BenchmarkBase
{
    private const int Expired = 10_000;
    private const int Kept = 1_000;

    private SessionBenchmarkWorld _world = null!;
    private Guid _sessionId;

    [GlobalSetup]
    public void Setup()
    {
        _world = SessionBenchmarkWorld.Create(FakeAgent.Exclusive());
        _sessionId = _world.AddSession(AgentSessionKindContract.Managed, "ext-prune").Id;
        Seed(_world.Harness.Time.GetUtcNow() - TimeSpan.FromDays(1), Kept);
        Refill();
        Prune().GetAwaiter().GetResult();
        var remaining = CountRows().GetAwaiter().GetResult();
        if (remaining != Kept)
        {
            throw new InvalidOperationException($"The prune left {remaining} rows instead of {Kept}.");
        }
    }

    [IterationSetup]
    public void Refill() => Seed(_world.Harness.Time.GetUtcNow() - TimeSpan.FromDays(60), Expired);

    [GlobalCleanup]
    public void Cleanup() => _world.Dispose();

    [Benchmark]
    public async Task Prune()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PruneResolvedPendingInputs>().RunAsync(CancellationToken.None);
    }

    private async Task<int> CountRows()
    {
        await using var scope = _world.Harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ILaneforgeStore>().ResolvedPendingInputs.CountAsync(CancellationToken.None);
    }

    private void Seed(DateTimeOffset resolvedAt, int count) =>
        _world.CommitAsync(work =>
        {
            for (var index = 0; index < count; index++)
            {
                work.Store.ResolvedPendingInputs.Add(new ResolvedPendingInputRecord
                {
                    Id = Guid.NewGuid(),
                    SessionId = _sessionId,
                    LaneId = _world.LaneId,
                    Kind = PendingInputKindContract.Approval,
                    Source = PendingInputSourceContract.Hook,
                    Status = PendingInputStatusContract.Answered,
                    Action = PendingInputActionContract.RunCommand,
                    CreatedAt = resolvedAt - TimeSpan.FromMinutes(1),
                    ResolvedAt = resolvedAt - TimeSpan.FromSeconds(index)
                });
            }
        }).GetAwaiter().GetResult();
}
