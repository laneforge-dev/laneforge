using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal sealed class SessionWorld(AppHarness harness, FakeAgent agent, RepositoryRecord repository, LaneRecord lane, LaneRecord mainLane) : IAsyncDisposable
{
    public AppHarness Harness { get; } = harness;

    public FakeAgent Agent { get; } = agent;

    public RepositoryRecord Repository { get; } = repository;

    public LaneRecord Lane { get; } = lane;

    public LaneRecord MainLane { get; } = mainLane;

    public static async Task<SessionWorld> CreateAsync(FakeAgent agent, Action<AppHarnessBuilder>? configure = null)
    {
        var builder = AppHarness.Create().WithFakeAgent(agent);
        configure?.Invoke(builder);
        var harness = builder.Build();
        await harness.InitializeAsync();
        var repository = Seed.Repository("/repo");
        var lane = Seed.Lane(repository.Id);
        var main = Seed.Lane(repository.Id, "main", kind: Contracts.Workspaces.Models.LaneKind.Main);
        main.WorktreePath = null;
        await harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.Lanes.Add(main);
        });
        return new SessionWorld(harness, agent, repository, lane, main);
    }

    public ValueTask DisposeAsync() => Harness.DisposeAsync();
}
