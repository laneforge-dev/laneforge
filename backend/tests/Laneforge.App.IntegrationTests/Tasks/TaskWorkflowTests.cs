using Laneforge.App.Abstraction.Startup;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Sessions.PendingInputs.Answer;
using Laneforge.App.Sessions.PendingInputs.List;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Get;
using Laneforge.App.Tasks.Lanes.Link;
using Laneforge.App.Tasks.List;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Move;
using Laneforge.App.Tasks.Workflow;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Get;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskWorkflowTests : IAsyncLifetime
{
    private readonly AppHarness _harness = AppHarness.Create().Build();
    private RepositoryRecord _repository = null!;
    private LaneRecord _lane = null!;
    private LaneRecord _second = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = Seed.Repository();
        _lane = Seed.Lane(_repository.Id, "feature");
        _second = Seed.Lane(_repository.Id, "second");
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(_repository.Id, "API"));
            work.Store.Lanes.Add(Seed.Lane(_repository.Id, "main", kind: LaneKind.Main));
            work.Store.Lanes.Add(_lane);
            work.Store.Lanes.Add(_second);
        });
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Fact]
    public async Task Linking_a_lane_moves_the_task_to_the_top_of_in_progress()
    {
        var running = await CreateAsync("Running", TaskStatusContract.InProgress);
        var task = await CreateAsync("Task");
        _harness.Time.Advance(TimeSpan.FromMinutes(1));

        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));

        linked.Status.Should().Be(TaskStatusContract.InProgress);
        linked.Revision.Should().Be(task.Revision + 2);
        linked.StatusChangedAt.Should().Be(_harness.Time.GetUtcNow());
        (await ListAsync()).Where(item => item.Status == TaskStatusContract.InProgress).Select(item => item.Id).Should().Equal(task.Id, running.Id);
        _harness.ClientEvents.Should().HavePublished<TaskUpdated>(updated => updated.Task.Id == task.Id && updated.Task.Status == TaskStatusContract.InProgress);
    }

    [Theory]
    [InlineData(TaskStatusContract.Review)]
    [InlineData(TaskStatusContract.Done)]
    [InlineData(TaskStatusContract.Cancelled)]
    public async Task Automation_never_moves_a_task_backwards_or_out_of_a_closed_column(TaskStatusContract status)
    {
        var task = await CreateAsync("Task", status);

        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));

        linked.Status.Should().Be(status);
        linked.Revision.Should().Be(task.Revision + 1);
    }

    [Fact]
    public async Task Manual_moves_stay_until_the_next_event()
    {
        var task = await CreateAsync("Task");
        var linked = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        var moved = await _harness.SendAsync(new MoveTaskCommand(task.Id, linked.Revision, TaskStatusContract.Todo, null, null));

        await RecoverAsync();
        (await GetAsync(task.Id)).Status.Should().Be(TaskStatusContract.Todo);

        _harness.Time.Advance(TimeSpan.FromMinutes(1));
        var again = await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _second.Id));

        moved.Status.Should().Be(TaskStatusContract.Todo);
        again.Status.Should().Be(TaskStatusContract.InProgress);
    }

    [Fact]
    public async Task Startup_reconcile_applies_links_and_merges_that_missed_their_event()
    {
        var linkedOnly = await CreateAsync("Linked");
        var merged = await CreateAsync("Merged");
        var current = await CreateAsync("Current", TaskStatusContract.Todo);
        _harness.Time.Advance(TimeSpan.FromMinutes(1));
        var later = _harness.Time.GetUtcNow();
        var third = Seed.Lane(_repository.Id, "third");
        await _harness.CommitAsync(work =>
        {
            work.Store.Lanes.Add(third);
            work.Store.TaskLanes.Add(new TaskLaneRecord { TaskId = linkedOnly.Id, LaneId = _lane.Id, LinkedAt = later });
            work.Store.TaskLanes.Add(new TaskLaneRecord { TaskId = merged.Id, LaneId = _second.Id, LinkedAt = later });
            work.Store.TaskLanes.Add(new TaskLaneRecord { TaskId = current.Id, LaneId = third.Id, LinkedAt = current.StatusChangedAt });
            _second.MergedAt = later;
            work.Store.Lanes.Update(_second);
        });

        await RecoverAsync();
        await RecoverAsync();

        var linkedTask = await GetAsync(linkedOnly.Id);
        linkedTask.Status.Should().Be(TaskStatusContract.InProgress);
        linkedTask.Revision.Should().Be(linkedOnly.Revision + 1);
        (await GetAsync(merged.Id)).Status.Should().Be(TaskStatusContract.Done);
        (await GetAsync(current.Id)).Status.Should().Be(TaskStatusContract.Todo);
    }

    [Fact]
    public async Task A_task_with_several_lanes_is_done_only_when_every_lane_is_merged_or_closed()
    {
        var task = await CreateAsync("Task");
        await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _lane.Id));
        await _harness.SendAsync(new LinkTaskLaneCommand(task.Id, _second.Id));
        _harness.Time.Advance(TimeSpan.FromMinutes(1));
        await _harness.CommitAsync(work =>
        {
            _lane.MergedAt = _harness.Time.GetUtcNow();
            work.Store.Lanes.Update(_lane);
        });

        await RecoverAsync();
        var waiting = await GetAsync(task.Id);

        await _harness.CommitAsync(work =>
        {
            _second.Status = LaneStatus.Deleted;
            work.Store.Lanes.Update(_second);
        });
        await RecoverAsync();

        waiting.Status.Should().Be(TaskStatusContract.InProgress);
        (await GetAsync(task.Id)).Status.Should().Be(TaskStatusContract.Done);
    }

    [Fact]
    public async Task Pull_request_and_merge_move_the_task_to_review_then_done()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        await world.Harness.SendAsync(new AddTaskPrefixCommand(repository.Id, "WEB"));
        var lane = await ReadyLaneAsync(world, repository.Id);
        var task = await world.Harness.SendAsync(new CreateTaskCommand(repository.Id, "Feature", null, null, null, null));
        await world.Harness.SendAsync(new LinkTaskLaneCommand(task.Id, lane.Id));

        await world.Harness.SendAsync(new CreatePullRequestCommand(repository.Id, lane.Id, "Feature", "Body", false, true));
        var review = await world.Harness.QueryAsync(new GetTaskQuery(task.Id));
        world.GitHub.WithPullRequest(lane.Branch!, new GitHubPullRequest(1, "Feature", "https://github.com/o/r/pull/1", GitHubPullRequestState.Merged, false, GitHubChecks.Passing, GitHubReview.Approved, false));
        await world.Harness.QueryAsync(new GetLanePullRequestQuery(repository.Id, lane.Id));

        review.Status.Should().Be(TaskStatusContract.Review);
        world.GitHub.Created.Should().ContainSingle().Which.Body.Should().Be("Body");
        await Eventually.UntilAsync(async _ => (await world.Harness.QueryAsync(new GetTaskQuery(task.Id))).Status == TaskStatusContract.Done, cancellationToken: Token);
    }

    [Fact]
    public async Task Needs_you_follows_the_pending_inputs_of_a_linked_lane()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(AgentEvents.Approval("req-1", "Bash")));
        await using var world = await SessionWorld.CreateAsync(agent);
        await world.Harness.CommitAsync(work =>
        {
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(world.Repository.Id, "API"));
        });
        var task = await world.Harness.SendAsync(new CreateTaskCommand(world.Repository.Id, "Task", null, null, null, null));
        await world.Harness.SendAsync(new LinkTaskLaneCommand(task.Id, world.Lane.Id));

        await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, world.Lane.Id, "go", null, []));
        var open = await OpenAsync(world.Harness);
        await Eventually.UntilAsync(() => Published(world.Harness, task.Id, needsYou: true), cancellationToken: Token);
        (await world.Harness.QueryAsync(new GetTaskQuery(task.Id))).NeedsYou.Should().BeTrue();

        await world.Harness.SendAsync(new AnswerPendingInputCommand(open.Id, PendingInputDecisionContract.Allow, null, new Dictionary<string, string>(), null));

        await Eventually.UntilAsync(() => Published(world.Harness, task.Id, needsYou: false, after: true), cancellationToken: Token);
        (await world.Harness.QueryAsync(new GetTaskQuery(task.Id))).NeedsYou.Should().BeFalse();
    }

    private static bool Published(AppHarness harness, Guid taskId, bool needsYou, bool after = false)
    {
        var updates = harness.ClientEvents.Published<TaskUpdated>().Where(updated => updated.Task.Id == taskId).ToList();
        if (!after)
        {
            return updates.Any(updated => updated.Task.NeedsYou == needsYou);
        }

        var opened = updates.FindIndex(updated => updated.Task.NeedsYou);
        return opened >= 0 && updates.Skip(opened + 1).Any(updated => !updated.Task.NeedsYou);
    }

    private static async Task<PendingInputContract> OpenAsync(AppHarness harness)
    {
        IReadOnlyList<PendingInputContract> open = [];
        await Eventually.UntilAsync(async _ =>
        {
            open = await harness.QueryAsync(new GetPendingInputsQuery(PendingInputStateContract.Open, null, 20));
            return open.Count > 0;
        }, cancellationToken: Token);
        return open.Single();
    }

    private static async Task<LaneContract> ReadyLaneAsync(WorkspaceWorld world, Guid repositoryId)
    {
        var lane = await world.CreateLaneAsync(repositoryId, "feature");
        var path = lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };
        return lane;
    }

    private Task<TaskContract> CreateAsync(string title, TaskStatusContract? status = null) =>
        _harness.SendAsync(new CreateTaskCommand(_repository.Id, title, null, status, null, null));

    private Task<TaskContract> GetAsync(Guid taskId) => _harness.QueryAsync(new GetTaskQuery(taskId));

    private Task<IReadOnlyList<TaskContract>> ListAsync() => _harness.QueryAsync(new GetTasksQuery(_repository.Id));

    private async Task RecoverAsync()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetServices<IStartupRecovery>().OfType<TaskWorkflowReconciler>().Single().RecoverAsync(Token);
    }
}
