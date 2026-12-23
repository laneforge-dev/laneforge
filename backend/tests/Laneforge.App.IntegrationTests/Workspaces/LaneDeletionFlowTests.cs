using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Transcripts;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Workspaces.Lanes.Deletions.Cancel;
using Laneforge.App.Workspaces.Lanes.Deletions.Request;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Commands;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneDeletionFlowTests
{
    private static readonly TimeSpan QuietWindow = TimeSpan.FromMinutes(2);

    [Fact]
    public async Task When_idle_waits_while_a_run_is_running_and_deletes_once_it_is_idle()
    {
        var agent = FakeAgent.Exclusive();
        var session = new FakeAgentSession("ext-running", new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Running, "ext-running")));
        agent.Sessions.NextSession(session);
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, target.Lane.Id, "work", null, []));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Running, cancellationToken: TestContext.Current.CancellationToken);

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.WhenIdle, true, false));
        await world.Harness.ProcessDeletionsAsync();

        (await DeletionAsync(world, target.Lane.Id))!.Status.Should().Be(LaneDeletionStatus.Waiting);
        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Ready);

        await session.EmitAsync(AgentEvents.Status(AgentStatus.Idle));
        await Eventually.UntilAsync(async _ =>
        {
            await world.Harness.ProcessDeletionsAsync();
            return (await LaneRowAsync(world, target.Lane.Id)).Status == LaneStatus.Deleted;
        }, cancellationToken: TestContext.Current.CancellationToken);

        (await DeletionAsync(world, target.Lane.Id)).Should().BeNull();
        (await world.Harness.SessionAsync(started.Id)).DeletedAt.Should().NotBeNull();
        session.Stopped.Should().BeTrue();
    }

    [Fact]
    public async Task When_idle_waits_for_the_quiet_window_of_an_observed_run()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        var transcript = Path.Combine(world.Root, "transcript.jsonl");
        await File.WriteAllTextAsync(transcript, "{}", TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(transcript, world.Harness.Time.GetUtcNow().UtcDateTime);
        agent.Transcripts.WithFiles("ext-observed", new AgentTranscriptFiles([transcript], []));
        await AddObservedAsync(world, agent, target, "ext-observed");

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.WhenIdle, true, false));
        await world.Harness.ProcessDeletionsAsync();

        (await DeletionAsync(world, target.Lane.Id))!.Status.Should().Be(LaneDeletionStatus.Waiting);

        world.Harness.Time.Advance(QuietWindow - TimeSpan.FromSeconds(1));
        await world.Harness.ProcessDeletionsAsync();

        (await DeletionAsync(world, target.Lane.Id))!.Status.Should().Be(LaneDeletionStatus.Waiting);

        world.Harness.Time.Advance(TimeSpan.FromSeconds(2));
        await world.Harness.ProcessDeletionsAsync();

        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Deleted);
    }

    [Fact]
    public async Task Cancelling_while_the_idle_check_runs_keeps_the_lane()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        var session = Seed.Session(target.Repository.Id, target.Lane.Id);
        session.AgentId = agent.Descriptor.Id;
        session.ExternalSessionId = "ext-idle";
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        var checking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        agent.Transcripts.OnFind(() =>
        {
            checking.TrySetResult();
            return cancelled.Task;
        });

        await world.Harness.CommitAsync(work => work.Store.LaneDeletions.Add(new LaneDeletionRecord
        {
            Id = Guid.NewGuid(),
            RepositoryId = target.Repository.Id,
            LaneId = target.Lane.Id,
            Mode = LaneDeletionMode.WhenIdle,
            Status = LaneDeletionStatus.Waiting,
            RemoveWorktree = true,
            RequestedAt = Seed.Now
        }));
        var processing = world.Harness.ProcessDeletionsAsync();
        await checking.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        await world.Harness.SendAsync(new CancelLaneDeletionCommand(target.Repository.Id, target.Lane.Id));
        cancelled.SetResult();
        await processing;

        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Ready);
        RemoveCalls(world).Should().Be(0);
    }

    [Fact]
    public async Task Deleting_removes_transcripts_through_the_agent_and_soft_deletes_sessions()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        var files = new AgentTranscriptFiles(["/agent/ext-1.jsonl"], ["/agent/ext-1"]);
        agent.Transcripts.WithFiles("ext-1", files);
        var session = await AddObservedAsync(world, agent, target, "ext-1");
        await world.Harness.CommitAsync(work => work.Store.CostRecords.Add(Seed.Cost(session, 1)));

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.Now, true, true));
        await world.Harness.ProcessDeletionsAsync();

        agent.Transcripts.Deleted.Should().Contain(files);
        (await world.Harness.SessionAsync(session.Id)).DeletedAt.Should().NotBeNull();
        world.Harness.ClientEvents.Should().HavePublished<AgentSessionDeleted>(deleted => deleted.SessionId == session.Id && deleted.LaneId == target.Lane.Id);
        var cost = await world.Harness.LoadAsync((store, token) => store.CostRecords.FirstOrDefaultAsync(row => row.SessionId == session.Id, token));
        cost!.LaneId.Should().Be(target.Lane.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deleting_always_removes_the_transcripts_and_the_other_agent_files_only_when_asked(bool removeAgentFiles)
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        var files = new AgentTranscriptFiles(["/agent/ext-1.jsonl"], ["/agent/ext-1"]);
        agent.Transcripts.WithFiles("ext-1", files);
        await AddObservedAsync(world, agent, target, "ext-1");

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.Now, true, removeAgentFiles));
        await world.Harness.ProcessDeletionsAsync();

        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Deleted);
        agent.Transcripts.Deleted.Should().Equal(files);
        agent.Transcripts.DeletedWithLeftovers.Should().HaveCount(removeAgentFiles ? 1 : 0);
    }

    [Fact]
    public async Task Deleting_keeps_the_worktree_when_asked()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        agent.Transcripts.WithFiles("ext-1", new AgentTranscriptFiles(["/agent/ext-1.jsonl"], []));
        await AddObservedAsync(world, agent, target, "ext-1");

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.Now, false, false));
        await world.Harness.ProcessDeletionsAsync();

        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Deleted);
        Directory.Exists(target.Lane.WorktreePath).Should().BeTrue();
    }

    [Fact]
    public async Task A_failed_delete_records_the_attempt_and_is_retried()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => Configure(builder.WithFakeAgent(agent)));
        var target = await LaneAsync(world);
        agent.Transcripts.FailDelete("ext-1", "file is locked");
        await AddObservedAsync(world, agent, target, "ext-1");

        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.Now, true, true));
        await world.Harness.ProcessDeletionsAsync();

        var failed = await DeletionAsync(world, target.Lane.Id);
        failed!.Status.Should().Be(LaneDeletionStatus.Deleting);
        failed.Attempts.Should().BeGreaterThanOrEqualTo(1);
        failed.LastError.Should().Contain("file is locked");
        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Deleting);

        agent.Transcripts.AllowDelete("ext-1");
        await world.Harness.ProcessDeletionsAsync();

        (await LaneRowAsync(world, target.Lane.Id)).Status.Should().Be(LaneStatus.Deleted);
        (await DeletionAsync(world, target.Lane.Id)).Should().BeNull();
    }

    [Fact]
    public async Task A_restart_resumes_a_deletion_that_was_deleting()
    {
        await using var world = await WorkspaceWorld.CreateAsync(Configure);
        var target = await LaneAsync(world);
        world.Git.HoldNext(GitCommand.WorktreeRemove, new TaskCompletionSource().Task);
        await world.Harness.SendAsync(new RequestLaneDeletionCommand(target.Repository.Id, target.Lane.Id, LaneDeletionMode.Now, true, false));
        await Eventually.UntilAsync(() => RemoveCalls(world) == 1, cancellationToken: TestContext.Current.CancellationToken);
        (await DeletionAsync(world, target.Lane.Id))!.Status.Should().Be(LaneDeletionStatus.Deleting);

        await world.RestartAsync();

        await Eventually.UntilAsync(async _ => (await LaneRowAsync(world, target.Lane.Id)).Status == LaneStatus.Deleted, cancellationToken: TestContext.Current.CancellationToken);
        (await DeletionAsync(world, target.Lane.Id)).Should().BeNull();
        RemoveCalls(world).Should().Be(2);
        world.Git.State.Worktrees[world.RepositoryPath].Should().NotContain(worktree => worktree.Path == target.Lane.WorktreePath);
    }

    private static int RemoveCalls(WorkspaceWorld world)
    {
        lock (world.Git.State)
        {
            return world.Git.State.Calls.Count(call => call.Command == GitCommand.WorktreeRemove);
        }
    }

    private static void Configure(AppHarnessBuilder builder) =>
        builder.WithConfiguration("Laneforge:App:LaneDeletions:CheckInterval", "01:00:00")
            .WithConfiguration("Laneforge:App:LaneDeletions:QuietWindow", QuietWindow.ToString());

    private static async Task<AgentSessionRecord> AddObservedAsync(WorkspaceWorld world, FakeAgent agent, LaneWorld target, string externalSessionId)
    {
        var session = Seed.Session(target.Repository.Id, target.Lane.Id);
        session.Kind = AgentSessionKindContract.Observed;
        session.AgentId = agent.Descriptor.Id;
        session.ExternalSessionId = externalSessionId;
        session.Cwd = target.Lane.WorktreePath!;
        session.Status = AgentSessionStatusContract.Idle;
        session.LastResponseSequence = 1;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        return session;
    }

    private static Task<LaneDeletionRecord?> DeletionAsync(WorkspaceWorld world, Guid laneId) =>
        world.Harness.LoadAsync((store, token) => store.LaneDeletions.FirstOrDefaultAsync(row => row.LaneId == laneId, token));

    private static Task<LaneRecord> LaneRowAsync(WorkspaceWorld world, Guid laneId) =>
        world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(row => row.Id == laneId, token))!;

    private static async Task<LaneWorld> LaneAsync(WorkspaceWorld world)
    {
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        return new LaneWorld(repository, lane);
    }
}
