using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests.Support;

internal static class ServerSeeding
{
    public static async Task CommitAsync(this ServerHarness server, Action<IUnitOfWork> change)
    {
        await using var scope = server.App.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        change(work);
        await work.CommitAsync(TestContext.Current.CancellationToken);
    }

    public static async Task<AgentSessionRecord> AddSessionAsync(this ServerHarness server)
    {
        var now = server.App.Time.GetUtcNow();
        var repository = new RepositoryRecord
        {
            Id = Guid.NewGuid(),
            Path = "/repo",
            Name = "repo",
            BaseBranch = "main",
            RegisteredAt = now
        };
        var lane = new LaneRecord
        {
            Id = Guid.NewGuid(),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Ready,
            Name = "lane",
            Branch = "lane",
            WorktreePath = "/worktrees/lane",
            CreatedAt = now
        };
        var session = new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Managed,
            AgentId = new AgentId("fake-exclusive"),
            RepositoryId = repository.Id,
            LaneId = lane.Id,
            Cwd = "/repo",
            Status = AgentSessionStatusContract.Idle,
            CreatedAt = now,
            UpdatedAt = now
        };
        await server.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
        });
        return session;
    }
}
