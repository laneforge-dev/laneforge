using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Claude;
using Laneforge.Agents.Common;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laneforge.Benchmarks.Server;

internal sealed class ServerBenchmarkWorld
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private ServerBenchmarkWorld(ServerHarness harness) => Harness = harness;

    public ServerHarness Harness { get; }

    public HttpClient Cli => Harness.Cli.Http;

    public HttpClient Ui => Harness.Ui.Http;

    public static ServerBenchmarkWorld Start(AppHarnessBuilder builder)
    {
        builder.WithServices(services =>
        {
            services.RemoveAll<IAgentFactory>();
            services.AddSingleton<IAgentFactory, AgentFactory>();
        });
        var harness = new ServerHarness(builder);
        harness.InitializeAsync().AsTask().GetAwaiter().GetResult();
        return new ServerBenchmarkWorld(harness);
    }

    public static ServerBenchmarkWorld Start() => Start(AppHarness.Create().WithConfiguration("Logging:LogLevel:Default", "Warning"));

    public RepositoryRecord AddRepository(string path)
    {
        var repository = new RepositoryRecord { Id = Guid.NewGuid(), Path = path, Name = Path.GetFileName(path), BaseBranch = "main", RegisteredAt = Now };
        CommitAsync(work => work.Store.Repositories.Add(repository)).GetAwaiter().GetResult();
        return repository;
    }

    public AgentSessionRecord AddObservedClaudeSession(string externalSessionId, string cwd)
    {
        var repository = AddRepository(cwd);
        var lane = new LaneRecord
        {
            Id = Guid.NewGuid(),
            RepositoryId = repository.Id,
            Kind = LaneKind.Branch,
            Status = LaneStatus.Ready,
            Name = "lane",
            Branch = "lane",
            WorktreePath = cwd,
            CreatedAt = Now
        };
        var session = new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Observed,
            AgentId = ClaudeAgent.Id,
            RepositoryId = repository.Id,
            LaneId = lane.Id,
            ExternalSessionId = externalSessionId,
            Cwd = cwd,
            Status = AgentSessionStatusContract.Running,
            CreatedAt = Now,
            UpdatedAt = Now
        };
        CommitAsync(work =>
        {
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
        }).GetAwaiter().GetResult();
        return session;
    }

    public async Task CommitAsync(Action<IUnitOfWork> change)
    {
        await using var scope = Harness.App.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        change(work);
        await work.CommitAsync(CancellationToken.None);
    }

    public void Dispose() => Harness.DisposeAsync().AsTask().GetAwaiter().GetResult();
}
