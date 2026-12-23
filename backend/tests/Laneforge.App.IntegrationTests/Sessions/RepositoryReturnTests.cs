using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Observed.Import;
using Laneforge.App.Sessions.Observed.Scan;
using Laneforge.App.Settings.Models;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Testing.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class RepositoryReturnTests
{
    private static readonly DateTimeOffset First = Seed.Now.AddMinutes(-30);
    private static readonly DateTimeOffset Second = Seed.Now.AddMinutes(-20);
    private readonly FakeAgent _agent = FakeAgent.Exclusive();

    [Fact]
    public async Task A_session_removed_with_its_repository_returns_with_its_history_and_books_only_new_costs()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var removed = await world.RegisterAsync();
        AddLog(world, Cost(First, 1));
        var before = await ImportAsync(world);
        await world.Harness.SendAsync(new RemoveRepositoryCommand(removed.Id));
        var added = await world.RegisterAsync();
        _agent.ObservedSessions.AddChunk(Source, Chunk("c2", new PromptSent("hi", []), Cost(First, 1), Cost(Second, 2)));

        var folder = (await world.Harness.QueryAsync(new ScanSessionsQuery())).Folders.Should().ContainSingle().Subject;
        folder.Sessions.Should().ContainSingle().Which.SessionId.Should().BeNull();
        var after = await ImportAsync(world);

        after.Id.Should().Be(before.Id);
        after.LaneId.Should().Be(added.MainLaneId);
        after.TotalCostUsd.Should().Be(3);
        (await world.Harness.EventsAsync(after.Id)).Select(row => row.Kind).Should().Equal("prompt", "usage", "usage");
        var costs = await world.Harness.LoadAsync((store, token) => store.CostRecords.Where(cost => cost.SessionId == after.Id).OrderBy(cost => cost.EventSequence).ToListAsync(token));
        costs.Select(cost => (cost.RepositoryId, cost.CostUsd)).Should().Equal((removed.Id, 1d), (added.Id, 2d));
    }

    [Fact]
    public async Task A_returning_session_keeps_the_cost_from_before_it_was_cleared()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var removed = await world.RegisterAsync();
        AddLog(world, Cost(First, 1));
        var session = await world.Harness.SessionAsync((await ImportAsync(world)).Id);
        session.EarlierCostUsd = 0.5;
        session.TotalCostUsd = 1.5;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(session));
        await world.Harness.SendAsync(new RemoveRepositoryCommand(removed.Id));
        await world.RegisterAsync();
        _agent.ObservedSessions.AddChunk(Source, Chunk("c2", new PromptSent("hi", []), Cost(First, 1)) with { TotalCostUsd = 1.1 });

        (await ImportAsync(world)).TotalCostUsd.Should().BeApproximately(1.6, 1e-9);
    }

    [Fact]
    public async Task Discovery_brings_the_session_back()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var removed = await world.RegisterAsync();
        AddLog(world, Cost(First, 1));
        var before = await ImportAsync(world);
        await world.Harness.SendAsync(new RemoveRepositoryCommand(removed.Id));
        await world.RegisterAsync();
        _agent.ObservedSessions.AddChunk(Source, Chunk("c2", new PromptSent("hi", []), Cost(First, 1)));
        await world.Harness.Services.GetRequiredService<ISettings<GeneralSettings>>()
            .SaveAsync(new GeneralSettings { DiscoverSessions = true }, TestContext.Current.CancellationToken);

        await using (var scope = world.Harness.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ObservedIngestion>().RunAsync(TestContext.Current.CancellationToken);
        }

        (await world.Harness.SessionAsync(before.Id)).DeletedAt.Should().BeNull();
        (await world.Harness.LoadAsync((store, token) => store.CostRecords.CountAsync(token))).Should().Be(1);
    }

    [Fact]
    public async Task A_session_the_user_deleted_stays_deleted()
    {
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(_agent));
        var removed = await world.RegisterAsync();
        AddLog(world, Cost(First, 1));
        var session = await world.Harness.SessionAsync((await ImportAsync(world)).Id);
        session.DeletedAt = world.Harness.Time.GetUtcNow();
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(session));
        world.Harness.Time.Advance(TimeSpan.FromSeconds(1));
        await world.Harness.SendAsync(new RemoveRepositoryCommand(removed.Id));
        await world.RegisterAsync();

        var response = await world.Harness.SendAsync(new ImportSessionsCommand([Key]));

        response.Skipped.Should().ContainSingle().Which.Reason.Should().Be(SessionImportSkipReasonContract.Deleted);
    }

    private static ObservedSource Source { get; } = new("/logs/a.jsonl", 10, Seed.Now.AddMinutes(-1));

    private SessionImportKeyContract Key => new(_agent.Id().Value, "ext-1");

    private async Task<AgentSessionContract> ImportAsync(WorkspaceWorld world) =>
        (await world.Harness.SendAsync(new ImportSessionsCommand([Key]))).Imported.Should().ContainSingle().Subject;

    private void AddLog(WorkspaceWorld world, AgentEvent usage)
    {
        _agent.ObservedSessions.AddHead(new ObservedSessionHead(Source, "ext-1", world.RepositoryPath, "Title", "main", "hi", Source.ChangedAt));
        _agent.ObservedSessions.AddChunk(Source, Chunk("c1", new PromptSent("hi", []), usage));
    }

    private static UsageReported Cost(DateTimeOffset at, double usd)
    {
        var usage = AgentEvents.Usage("fable", 10, 5, usd);
        return usage with { Usage = usage.Usage with { OccurredAt = at } };
    }

    private static ObservedChunk Chunk(string next, params AgentEvent[] events) =>
        new("ext-1", null, null, null, null, events, ObservedTurn.Open, false, false, new ObservedCursor(next));
}
