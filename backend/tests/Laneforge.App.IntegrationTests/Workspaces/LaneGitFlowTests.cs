using Laneforge.Agents.Models.Events;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Workspaces.LaneGit.Commit;
using Laneforge.App.Workspaces.LaneGit.Exceptions;
using Laneforge.App.Workspaces.LaneGit.Pull;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Get;
using Laneforge.App.Workspaces.LaneGit.Status;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneGitFlowTests
{
    [Fact]
    public async Task Pull_with_a_clean_merge_succeeds()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        world.Git.State.Statuses[lane.WorktreePath!] = LaneStatuses.Clean(lane.Branch!, new GitUpstream("origin/lf/feature", new GitDivergence(1, 0)));
        world.Git.State.MergeResults.Enqueue(new GitMergeResult(GitMergeOutcome.Merged, [], "abcdef1234567890"));

        var result = await world.Harness.SendAsync(new PullLaneCommand(repository.Id, lane.Id));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        result.Output.Text.Should().Be("Merged.");
        world.Git.State.Calls.Should().Contain(call => call.Path == lane.WorktreePath && call.Command == GitCommand.Fetch);
    }

    [Fact]
    public async Task Pull_with_a_conflict_changes_nothing_and_returns_the_files_and_a_prompt()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        world.Git.State.Statuses[lane.WorktreePath!] = LaneStatuses.Clean(lane.Branch!, new GitUpstream("origin/lf/feature", new GitDivergence(1, 1)));
        world.Git.State.MergeResults.Enqueue(new GitMergeResult(GitMergeOutcome.Conflicts, ["src/app.cs"], null));
        var head = world.Git.State.Branches[world.RepositoryPath][lane.Branch!];

        var result = await world.Harness.SendAsync(new PullLaneCommand(repository.Id, lane.Id));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Conflict);
        result.ConflictedFiles.Should().Equal("src/app.cs");
        result.ResolvePrompt.Should().Contain("origin/lf/feature").And.Contain("src/app.cs");
        world.Git.State.Branches[world.RepositoryPath][lane.Branch!].Should().Be(head);
        world.Git.State.Calls.Should().NotContain(call => call.Path == lane.WorktreePath && (call.Command == GitCommand.Commit || call.Command == GitCommand.Merge));
    }

    [Fact]
    public async Task Pull_without_an_upstream_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        world.Git.State.Statuses[lane.WorktreePath!] = LaneStatuses.Clean(lane.Branch!, null);

        var act = () => world.Harness.SendAsync(new PullLaneCommand(repository.Id, lane.Id));

        var error = (await act.Should().ThrowAsync<GitUpstreamMissingException>()).Which;
        error.ErrorCode.Should().Be("Git.NoUpstream");
        error.Kind.Should().Be(LaneforgeErrorKind.Conflict);
        world.Git.State.Calls.Should().NotContain(call => call.Command == GitCommand.Fetch);
    }

    [Fact]
    public async Task Pull_during_a_merge_in_progress_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        world.Git.State.Statuses[lane.WorktreePath!] = LaneStatuses.Clean(lane.Branch!, new GitUpstream("origin/lf/feature", new GitDivergence(0, 0))) with { Operation = GitOperationKind.Merge };

        var act = () => world.Harness.SendAsync(new PullLaneCommand(repository.Id, lane.Id));

        var error = (await act.Should().ThrowAsync<GitOperationInProgressException>()).Which;
        error.ErrorCode.Should().Be("LaneGit.MergeInProgress");
        error.Kind.Should().Be(LaneforgeErrorKind.Conflict);
    }

    [Fact]
    public async Task Git_actions_while_an_agent_runs_on_the_lane_are_rejected()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(agent));
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, lane.Id, "work", null, []));

        var act = () => world.Harness.SendAsync(new CommitLaneChangesCommand(repository.Id, lane.Id, "Fix it", ["src/app.cs"]));

        var error = (await act.Should().ThrowAsync<LaneAgentRunningException>()).Which;
        error.ErrorCode.Should().Be("LaneGit.AgentRunning");
        error.Kind.Should().Be(LaneforgeErrorKind.Conflict);
        world.Git.State.Calls.Should().NotContain(call => call.Command == GitCommand.Commit);
    }

    [Fact]
    public async Task Git_actions_while_the_lane_agent_is_running_a_turn_are_rejected()
    {
        var agent = FakeAgent.Exclusive();
        var session = new FakeAgentSession("ext-running", new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Running, "ext-running")));
        agent.Sessions.NextSession(session);
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(agent));
        var target = await LaneAsync(world);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, target.Lane.Id, "work", null, []));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Running, cancellationToken: TestContext.Current.CancellationToken);

        var status = await world.Harness.QueryAsync(new GetLaneGitStatusQuery(target.Repository.Id, target.Lane.Id));
        var act = () => world.Harness.SendAsync(new CommitLaneChangesCommand(target.Repository.Id, target.Lane.Id, "Fix it", ["src/app.cs"]));

        status.AgentRunning.Should().BeTrue();
        (await act.Should().ThrowAsync<LaneAgentRunningException>()).Which.ErrorCode.Should().Be("LaneGit.AgentRunning");
        Commits(world).Should().Be(0);
    }

    [Fact]
    public async Task Git_actions_while_the_lane_agent_is_idle_are_allowed()
    {
        var agent = FakeAgent.Exclusive();
        var session = new FakeAgentSession("ext-idle", new FakeAgentScript().Then(AgentEvents.Status(AgentStatus.Running, "ext-idle"), AgentEvents.Status(AgentStatus.Idle)));
        agent.Sessions.NextSession(session);
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(agent));
        var target = await LaneAsync(world);
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, target.Lane.Id, "work", null, []));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Idle, cancellationToken: TestContext.Current.CancellationToken);

        var status = await world.Harness.QueryAsync(new GetLaneGitStatusQuery(target.Repository.Id, target.Lane.Id));
        await world.Harness.SendAsync(new CommitLaneChangesCommand(target.Repository.Id, target.Lane.Id, "Fix it", ["src/app.cs"]));

        status.AgentRunning.Should().BeFalse();
        Commits(world).Should().Be(1);
        session.Stopped.Should().BeFalse();
    }

    [Fact]
    public async Task Parallel_commits_on_one_repository_run_one_at_a_time()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var first = target.Lane;
        var second = await world.CreateLaneAsync(repository.Id, "second");
        var release = new TaskCompletionSource();
        world.Git.HoldNext(GitCommand.Commit, release.Task);

        var held = world.Harness.SendAsync(new CommitLaneChangesCommand(repository.Id, first.Id, "first", ["a.txt"]));
        await Eventually.UntilAsync(() => Commits(world) == 1, cancellationToken: TestContext.Current.CancellationToken);
        var waiting = world.Harness.SendAsync(new CommitLaneChangesCommand(repository.Id, second.Id, "second", ["b.txt"]));
        await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);

        Commits(world).Should().Be(1);
        waiting.IsCompleted.Should().BeFalse();
        release.SetResult();
        await Task.WhenAll(held, waiting);
        Commits(world).Should().Be(2);
    }

    [Fact]
    public async Task A_sign_out_found_while_viewing_the_pull_request_is_reported_as_the_status()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        world.GitHub.FailNextView(new GitHubUnavailableException(new GitHubAccess(GitHubAvailability.SignedOut, "gh", null, "Run gh auth login.")));

        var status = await world.Harness.QueryAsync(new GetLanePullRequestQuery(target.Repository.Id, target.Lane.Id));

        status.Should().Be(new LanePullRequestStatusContract(GitHubAvailabilityContract.SignedOut, "Run gh auth login.", null));
    }

    [Fact]
    public async Task Viewing_a_merged_pull_request_records_the_merge_once_in_the_background()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await LaneAsync(world);
        var repository = target.Repository;
        var lane = target.Lane;
        world.GitHub.WithPullRequest(lane.Branch!, new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Merged, false, GitHubChecks.Passing, GitHubReview.Approved, false));
        var viewedAt = world.Harness.Time.GetUtcNow();

        var status = await world.Harness.QueryAsync(new GetLanePullRequestQuery(repository.Id, lane.Id));

        status.PullRequest.Should().NotBeNull();
        await Eventually.UntilAsync(async token => (await MergedAtAsync(world, lane.Id)) is not null, cancellationToken: TestContext.Current.CancellationToken);
        (await MergedAtAsync(world, lane.Id)).Should().Be(viewedAt);

        world.Harness.Time.Advance(TimeSpan.FromMinutes(10));
        await world.Harness.QueryAsync(new GetLanePullRequestQuery(repository.Id, lane.Id));
        await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);

        (await MergedAtAsync(world, lane.Id)).Should().Be(viewedAt);
    }

    private static int Commits(WorkspaceWorld world)
    {
        lock (world.Git.State)
        {
            return world.Git.State.Calls.Count(call => call.Command == GitCommand.Commit);
        }
    }

    private static Task<DateTimeOffset?> MergedAtAsync(WorkspaceWorld world, Guid laneId) =>
        world.Harness.LoadAsync(async (store, token) => (await store.Lanes.FirstOrDefaultAsync(row => row.Id == laneId, token))!.MergedAt);

    private static async Task<LaneWorld> LaneAsync(WorkspaceWorld world)
    {
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        return new LaneWorld(repository, lane);
    }
}
