using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

internal sealed class SessionBenchmarkWorld
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private SessionBenchmarkWorld(AppHarness harness, FakeAgent agent, Guid repositoryId, Guid laneId)
    {
        Harness = harness;
        Agent = agent;
        RepositoryId = repositoryId;
        LaneId = laneId;
    }

    public AppHarness Harness { get; }

    public FakeAgent Agent { get; }

    public Guid RepositoryId { get; }

    public Guid LaneId { get; }

    public static SessionBenchmarkWorld Create(FakeAgent agent, params FakeAgent[] others)
    {
        var builder = AppHarness.Create().WithFakeAgent(agent);
        foreach (var other in others)
        {
            builder.WithFakeAgent(other);
        }

        var harness = builder.Build();
        harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        var repository = new RepositoryRecord { Id = Guid.NewGuid(), Path = "/repo", Name = "repo", BaseBranch = "main", RegisteredAt = Now };
        var lane = new LaneRecord
        {
            Id = Guid.NewGuid(),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Ready,
            Name = "lane",
            Branch = "lane",
            WorktreePath = "/worktrees/lane",
            CreatedAt = Now
        };
        var world = new SessionBenchmarkWorld(harness, agent, repository.Id, lane.Id);
        world.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
        }).GetAwaiter().GetResult();
        return world;
    }

    public AgentSessionRecord AddSession(AgentSessionKindContract kind, string externalSessionId)
    {
        var session = new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            AgentId = Agent.Descriptor.Id,
            RepositoryId = RepositoryId,
            LaneId = LaneId,
            ExternalSessionId = externalSessionId,
            Cwd = "/worktrees/lane",
            Status = AgentSessionStatusContract.Running,
            CreatedAt = Now,
            UpdatedAt = Now
        };
        CommitAsync(work => work.Store.AgentSessions.Add(session)).GetAwaiter().GetResult();
        return session;
    }

    public async Task CommitAsync(Action<IUnitOfWork> change)
    {
        await using var scope = Harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        change(work);
        await work.CommitAsync(CancellationToken.None);
    }

    public void Dispose() => Harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
}
