using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Observed.Import;
using Laneforge.App.Sessions.Observed.Scan;
using Laneforge.App.Sessions.Start;
using Laneforge.Common.Abstraction.Paths;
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
    public async Task Scan_leaves_out_sessions_from_worktrees_laneforge_made_for_lanes_that_are_gone()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await SessionWorld.CreateAsync(agent);
        var worktrees = world.Harness.Services.GetRequiredService<ILaneforgeDirectories>().Worktrees;
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddHead(new ObservedSessionHead(source, "ext-own", Path.Combine(worktrees, "web-app-0123", "dark-mode"), "Update from base", "lf/dark-mode", "hi", Recent));
        agent.ObservedSessions.AddHead(new ObservedSessionHead(new ObservedSource("/logs/b.jsonl", 10, Recent), "ext-outside", "/elsewhere", "Outside", null, "hi", Recent));

        var response = await world.Harness.QueryAsync(new ScanSessionsQuery());

        response.Folders.Should().ContainSingle().Which.Sessions.Should().ContainSingle().Which.ExternalSessionId.Should().Be("ext-outside");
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

    [Theory]
    [InlineData(ObservedTurn.Open, 1, AgentSessionStatusContract.Running, false, false)]
    [InlineData(ObservedTurn.Open, 3, AgentSessionStatusContract.Stopped, false, false)]
    [InlineData(ObservedTurn.Completed, 3, AgentSessionStatusContract.Idle, true, true)]
    [InlineData(ObservedTurn.Completed, 31, AgentSessionStatusContract.Stopped, true, false)]
    [InlineData(ObservedTurn.Aborted, 3, AgentSessionStatusContract.Idle, false, false)]
    [InlineData(ObservedTurn.Aborted, 31, AgentSessionStatusContract.Stopped, false, false)]
    public async Task The_turn_and_its_age_decide_status_and_response(ObservedTurn turn, int ageMinutes, AgentSessionStatusContract status, bool hasResponse, bool unread)
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Seed.Now.AddMinutes(-ageMinutes));
        agent.ObservedSessions.AddHead(new ObservedSessionHead(source, "ext-1", "/worktrees/lane", null, null, "hi", source.ChangedAt));
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c1", new PromptSent("hi", []), AgentEvents.Text("hello")) with { Turn = turn });
        await using var world = await SessionWorld.CreateAsync(agent);

        var response = await world.Harness.SendAsync(new ImportSessionsCommand([new SessionImportKeyContract(agent.Id().Value, "ext-1")]));

        var sessionId = response.Imported.Single().Id;
        var session = await world.Harness.LoadAsync((store, token) => store.AgentSessions.FirstOrDefaultAsync(row => row.Id == sessionId, token));
        session!.Status.Should().Be(status);
        session.LastResponseSequence.HasValue.Should().Be(hasResponse);
        (session.LastResponseSequence != session.ReviewedSequence).Should().Be(unread);
    }

    [Fact]
    public async Task Terminal_answer_is_unread_until_the_next_terminal_prompt()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        await FollowAsync(world, source, session.Id);

        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c1", new PromptSent("fix", []), AgentEvents.Text("fixed")) with { Turn = ObservedTurn.Completed });
        await RunScanAsync(world);
        var unread = await world.Harness.SessionAsync(session.Id);
        agent.ObservedSessions.ChangeSource(source with { ChangedAt = Recent.AddSeconds(1) });
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c2", new PromptSent("thanks", [])));
        await RunScanAsync(world);
        var read = await world.Harness.SessionAsync(session.Id);

        unread.Status.Should().Be(AgentSessionStatusContract.Idle);
        unread.LastResponseSequence.Should().NotBeNull().And.NotBe(unread.ReviewedSequence);
        read.Status.Should().Be(AgentSessionStatusContract.Running);
        read.ReviewedSequence.Should().Be(unread.LastResponseSequence);
    }

    [Fact]
    public async Task Turn_without_an_answer_does_not_report_the_text_of_an_aborted_turn()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c1", AgentEvents.Text("partial"), new PromptSent("stop", [])) with { Turn = ObservedTurn.Completed });
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        await FollowAsync(world, source, session.Id);

        await RunScanAsync(world);

        (await world.Harness.SessionAsync(session.Id)).LastResponseSequence.Should().BeNull();
    }

    [Theory]
    [InlineData(ObservedTurn.Open, 3)]
    [InlineData(ObservedTurn.Completed, 31)]
    public async Task Quiet_terminal_sessions_stop_without_a_new_log_line(ObservedTurn turn, int quietMinutes)
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c1", AgentEvents.Text("hello")) with { Turn = turn });
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        await FollowAsync(world, source, session.Id);
        await RunScanAsync(world);
        var active = await world.Harness.SessionAsync(session.Id);

        world.Harness.Time.Advance(TimeSpan.FromMinutes(quietMinutes));
        await RunScanAsync(world);
        var settled = await world.Harness.SessionAsync(session.Id);
        await RunScanAsync(world);

        active.Status.Should().NotBe(AgentSessionStatusContract.Stopped);
        settled.Status.Should().Be(AgentSessionStatusContract.Stopped);
        (await world.Harness.SessionAsync(session.Id)).Revision.Should().Be(settled.Revision);
    }

    [Fact]
    public async Task Replaced_log_adds_no_events_again()
    {
        var agent = FakeAgent.Exclusive();
        var source = new ObservedSource("/logs/a.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(source, Chunk("ext-1", "c9", AgentEvents.Text("again")) with { Restarted = true });
        await using var world = await SessionWorld.CreateAsync(agent);
        var session = await world.AddObservedAsync("ext-1");
        await FollowAsync(world, source, session.Id);

        await RunScanAsync(world);

        (await world.Harness.EventsAsync(session.Id)).Should().BeEmpty();
        (await world.Harness.LoadAsync((store, token) => store.ObservedCursors.FirstOrDefaultAsync(row => row.Path == source.Key, token)))!.Cursor.Should().Be("c9");
    }

    [Fact]
    public async Task One_log_is_never_read_twice_at_the_same_time()
    {
        var reading = 0;
        var overlaps = 0;
        var agent = FakeAgent.Exclusive();
        var known = new ObservedSource("/logs/known.jsonl", 10, Recent);
        agent.ObservedSessions.AddChunk(known, Chunk("ext-1", "c1", AgentEvents.Text("one")));
        agent.ObservedSessions.BeforeRead(async () =>
        {
            if (Interlocked.Increment(ref reading) > 1)
            {
                Interlocked.Increment(ref overlaps);
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
            Interlocked.Decrement(ref reading);
        });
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

        await Task.WhenAll(RunScanAsync(world), RunScanAsync(world), RunScanAsync(world));

        overlaps.Should().Be(0);
        (await world.Harness.EventsAsync(session.Id)).Should().ContainSingle();
    }

    private static async Task RunScanAsync(SessionWorld world)
    {
        await using var scope = world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ObservedIngestion>().RunAsync(TestContext.Current.CancellationToken);
    }

    private static Task FollowAsync(SessionWorld world, ObservedSource source, Guid sessionId) =>
        world.Harness.CommitAsync(work => work.Store.ObservedCursors.Add(new App.Sessions.Models.ObservedCursorRecord
        {
            Path = source.Key,
            SessionId = sessionId,
            Cursor = "c0",
            LastWriteTime = Seed.Now.AddHours(-1),
            UpdatedAt = Seed.Now
        }));

    private static ObservedChunk Chunk(string externalSessionId, string next, params AgentEvent[] events) =>
        new(externalSessionId, null, null, null, null, events, ObservedTurn.Open, false, false, new ObservedCursor(next));
}
