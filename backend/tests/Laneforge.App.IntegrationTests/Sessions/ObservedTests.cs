using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Observed.Import;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class ObservedTests
{
    private static readonly DateTimeOffset Recent = Seed.Now.AddMinutes(-1);

    [Fact]
    public async Task Import_binds_the_lane_from_the_folder_and_applies_the_log()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddHead(new ObservedSessionHead(source, "ext-1", "/worktrees/lane/src", "Title", "lane", "hi", Recent));
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c1", new PromptSent("hi", []), AgentEvents.Text("hello")));
        await using var world = await SessionWorld.CreateAsync(agent);

        var response = await world.Harness.SendAsync(new ImportSessionsCommand([new SessionImportKeyContract(agent.Id().Value, "ext-1")]));

        var imported = response.Imported.Should().ContainSingle().Subject;
        imported.LaneId.Should().Be(world.Lane.Id);
        imported.Kind.Should().Be(AgentSessionKindContract.Observed);
        (await world.Harness.EventsAsync(imported.Id)).Select(row => row.Kind).Should().Equal("prompt", "text");
        world.Harness.ClientEvents.Should().HavePublished<AgentEventsAppended>(appended => appended.SessionId == imported.Id && appended.LaneId == world.Lane.Id);
    }

    [Fact]
    public async Task Import_of_an_unregistered_folder_is_skipped()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddHead(new ObservedSessionHead(source, "ext-1", "/elsewhere", null, null, "hi", Recent));
        await using var world = await SessionWorld.CreateAsync(agent);

        var response = await world.Harness.SendAsync(new ImportSessionsCommand([new SessionImportKeyContract(agent.Id().Value, "ext-1")]));

        response.Skipped.Should().ContainSingle().Which.Reason.Should().Be(SessionImportSkipReasonContract.NotRegistered);
    }

    [Fact]
    public async Task Import_of_a_deleted_session_is_skipped()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddHead(new ObservedSessionHead(source, "ext-1", "/worktrees/lane", null, null, "hi", Recent));
        await using var world = await SessionWorld.CreateAsync(agent);
        var deleted = await world.AddObservedAsync("ext-1");
        deleted.DeletedAt = Seed.Now;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Update(deleted));

        var response = await world.Harness.SendAsync(new ImportSessionsCommand([new SessionImportKeyContract(agent.Id().Value, "ext-1")]));

        response.Skipped.Should().ContainSingle().Which.Reason.Should().Be(SessionImportSkipReasonContract.Deleted);
    }

    [Fact]
    public async Task Scan_follows_imported_sessions_and_ignores_unknown_logs_when_discovery_is_off()
    {
        var agent = FakeAgent.Exclusive();
        var known = new ObservedSource("/logs/known.jsonl", 10, Recent);
        var unknown = new ObservedSource("/logs/unknown.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(known, Chunk("ext-1", "c1", AgentEvents.Text("one")));
        agent.ObservedSessions.AddChunk(unknown, Chunk("ext-2", "c1", AgentEvents.Text("two")));
        agent.ObservedSessions.AddHead(new ObservedSessionHead(unknown, "ext-2", "/worktrees/lane", null, null, "two", Recent));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        await world.Harness.CommitAsync(work => work.Store.ObservedCursors.Add(new App.Sessions.Models.ObservedCursorRecord
        {
            Path = known.Key,
            SessionId = session.Id,
            Cursor = "c0",
            LastWriteTime = Seed.Now.AddHours(-1),
            UpdatedAt = Seed.Now
        }));

        await RunScanAsync(world);

        (await world.Harness.EventsAsync(session.Id)).Should().ContainSingle();
        var sessions = await world.Harness.LoadAsync((store, token) => store.AgentSessions.ToListAsync(token));
        sessions.Should().ContainSingle();
    }

    [Fact]
    public async Task Managed_sessions_only_advance_the_cursor()
    {
        var agent = FakeAgent.Exclusive();
        var known = new ObservedSource("/logs/known.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(known, Chunk("ext-1", "c1", AgentEvents.Text("one")));
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        session.Kind = AgentSessionKindContract.Managed;
        await world.Harness.CommitAsync(work =>
        {
            work.Store.AgentSessions.Update(session);
            work.Store.ObservedCursors.Add(new App.Sessions.Models.ObservedCursorRecord
            {
                Path = known.Key,
                SessionId = session.Id,
                Cursor = "c0",
                LastWriteTime = Seed.Now.AddHours(-1),
                UpdatedAt = Seed.Now
            });
        });

        await RunScanAsync(world);

        (await world.Harness.EventsAsync(session.Id)).Should().BeEmpty();
        var cursor = await world.Harness.LoadAsync((store, token) => store.ObservedCursors.FirstOrDefaultAsync(row => row.Path == known.Key, token));
        cursor!.Cursor.Should().Be("c1");
    }

    private static async Task RunScanAsync(SessionWorld world)
    {
        await using var scope = world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ObservedIngestion>().RunAsync(TestContext.Current.CancellationToken);
    }

    private static ObservedChunk Chunk(string externalSessionId, string next, params AgentEvent[] events) =>
        new(externalSessionId, null, null, null, null, events, false, false, false, new ObservedCursor(next));
}
