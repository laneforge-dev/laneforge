using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Tasks.Archive;
using Laneforge.App.Tasks.Create;
using Laneforge.App.Tasks.Delete;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Issues.Import;
using Laneforge.App.Tasks.Issues.Link;
using Laneforge.App.Tasks.Issues.List;
using Laneforge.App.Tasks.Issues.Refresh;
using Laneforge.App.Tasks.Issues.Repositories;
using Laneforge.App.Tasks.Labels.List;
using Laneforge.App.Tasks.Lanes.Link;
using Laneforge.App.Tasks.List;
using Laneforge.App.Tasks.Move;
using Laneforge.App.Tasks.StartLane;
using Laneforge.App.Tasks.Update;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.TaskPrefixes.Add;
using Laneforge.Contracts.Tasks.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Git;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Tasks;

public sealed class TaskIssueTests : IAsyncLifetime
{
    private readonly FakeGitHub _gitHub = new();
    private readonly AppHarness _harness;
    private RepositoryRecord _repository = null!;

    public TaskIssueTests()
    {
        _harness = AppHarness.Create().WithGitHub(_gitHub).Build();
    }

    public async ValueTask InitializeAsync()
    {
        await _harness.InitializeAsync();
        _repository = Seed.Repository();
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(_repository);
            work.Store.RepositoryTaskPrefixes.Add(Seed.TaskPrefix(_repository.Id, "API"));
            work.Store.Lanes.Add(Seed.Lane(_repository.Id, "main", kind: LaneKind.Main));
        });
        _gitHub
            .WithIssue(Issue(7, "Crash on start", "It crashes.\n- [ ] fix", "bug", "ui"))
            .WithIssue(Issue(8, "Docs", "", "docs"));
    }

    public ValueTask DisposeAsync() => _harness.DisposeAsync();

    [Theory]
    [InlineData(GitHubAvailability.Available, true)]
    [InlineData(GitHubAvailability.SignedOut, true)]
    [InlineData(GitHubAvailability.CliMissing, true)]
    [InlineData(GitHubAvailability.NoGitHubRemote, false)]
    public async Task Issue_repositories_are_the_repositories_with_a_GitHub_remote(GitHubAvailability availability, bool listed)
    {
        _gitHub.Access = new GitHubAccess(availability, null, null, null);

        var repositories = await _harness.QueryAsync(new GetIssueRepositoriesQuery());

        if (listed)
        {
            repositories.Should().Equal(_repository.Id);
        }
        else
        {
            repositories.Should().BeEmpty();
        }
    }

    [Fact]
    public async Task Import_creates_tasks_with_labels_and_issue_and_marks_them_imported()
    {
        var imported = await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7, 8]));
        var again = await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7]));
        var listed = await _harness.QueryAsync(new GetRepositoryIssuesQuery(_repository.Id));

        imported.Should().HaveCount(2);
        var crash = imported[0];
        crash.Title.Should().Be("Crash on start");
        crash.Description.Should().Be("It crashes.\n- [ ] fix");
        crash.Status.Should().Be(TaskStatusContract.Backlog);
        crash.Labels.Select(label => label.Name).Should().Equal("bug", "ui");
        crash.Issue.Should().Be(new TaskIssueContract(7, "https://github.com/o/r/issues/7"));
        crash.Checklist.Should().Be(new TaskChecklistContract(0, 1));
        again.Should().ContainSingle().Which.Id.Should().Be(crash.Id);
        (await _harness.QueryAsync(new GetTasksQuery(_repository.Id))).Should().HaveCount(2);
        (await _harness.QueryAsync(new GetTaskLabelsQuery(_repository.Id))).Select(label => label.Name).Should().BeEquivalentTo("bug", "ui", "docs");
        listed.Should().OnlyContain(issue => issue.Imported);
    }

    [Fact]
    public async Task List_reports_open_issues_not_yet_imported()
    {
        await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [8]));

        var listed = await _harness.QueryAsync(new GetRepositoryIssuesQuery(_repository.Id));

        listed.Should().BeEquivalentTo([
            new GitHubIssueContract(7, "node-7", "Crash on start", "https://github.com/o/r/issues/7", ["bug", "ui"], false),
            new GitHubIssueContract(8, "node-8", "Docs", "https://github.com/o/r/issues/8", ["docs"], true)
        ]);
    }

    [Theory]
    [InlineData(GitHubAvailability.NoGitHubRemote, ErrorCodes.TaskIssuesNoGitHubRemote)]
    [InlineData(GitHubAvailability.CliMissing, ErrorCodes.TaskIssuesCliMissing)]
    [InlineData(GitHubAvailability.SignedOut, ErrorCodes.TaskIssuesSignedOut)]
    public async Task Listing_without_github_access_names_the_reason(GitHubAvailability availability, string code)
    {
        _gitHub.Access = new GitHubAccess(availability, null, null, "unavailable");

        var list = () => _harness.QueryAsync(new GetRepositoryIssuesQuery(_repository.Id));
        var import = () => _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7]));

        (await list.Should().ThrowAsync<TaskIssuesUnavailableException>()).Which.ErrorCode.Should().Be(code);
        (await import.Should().ThrowAsync<TaskIssuesUnavailableException>()).Which.ErrorCode.Should().Be(code);
    }

    [Fact]
    public async Task Import_of_an_unknown_issue_creates_nothing()
    {
        var act = () => _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7, 99]));
        var empty = () => _harness.SendAsync(new ImportIssuesCommand(_repository.Id, []));

        (await act.Should().ThrowAsync<TaskIssueNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskIssueNotFound);
        (await empty.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        (await _harness.QueryAsync(new GetTasksQuery(_repository.Id))).Should().BeEmpty();
    }

    [Fact]
    public async Task Refresh_overwrites_title_and_description_once_with_a_revision_check()
    {
        var task = (await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7])))[0];
        _gitHub.WithIssue(Issue(7, "Crash on start (macOS)", "Updated body", "bug"));

        var refreshed = await _harness.SendAsync(new RefreshTaskFromIssueCommand(task.Id, task.Revision));
        var stale = () => _harness.SendAsync(new RefreshTaskFromIssueCommand(task.Id, task.Revision));

        refreshed.Title.Should().Be("Crash on start (macOS)");
        refreshed.Description.Should().Be("Updated body");
        refreshed.Revision.Should().Be(task.Revision + 1);
        refreshed.Labels.Select(label => label.Name).Should().Equal("bug", "ui");
        (await stale.Should().ThrowAsync<TaskRevisionConflictException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskRevisionConflict);
    }

    [Fact]
    public async Task Refresh_adds_new_issue_labels_and_keeps_local_ones()
    {
        var task = (await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7])))[0];
        var local = await _harness.SendAsync(new UpdateTaskCommand(task.Id, task.Revision, null, null, null, ["bug", "ui", "local"]));
        _gitHub.WithIssue(Issue(7, "Crash on start", "It crashes.", "bug", "regression"));

        var refreshed = await _harness.SendAsync(new RefreshTaskFromIssueCommand(task.Id, local.Revision));

        refreshed.Labels.Select(label => label.Name).Should().BeEquivalentTo("bug", "ui", "local", "regression");
    }

    [Fact]
    public async Task Import_brings_back_the_archived_or_trashed_task_of_an_issue()
    {
        var archived = (await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7])))[0];
        var trashed = (await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [8])))[0];
        var done = await _harness.SendAsync(new MoveTaskCommand(archived.Id, archived.Revision, TaskStatusContract.Done, null, null));
        await _harness.SendAsync(new ArchiveTaskCommand(archived.Id, done.Revision));
        await _harness.SendAsync(new DeleteTaskCommand(trashed.Id, trashed.Revision));

        var listed = await _harness.QueryAsync(new GetRepositoryIssuesQuery(_repository.Id));
        var imported = await _harness.SendAsync(new ImportIssuesCommand(_repository.Id, [7, 8]));

        listed.Should().OnlyContain(issue => !issue.Imported);
        imported.Select(task => task.Id).Should().Equal(archived.Id, trashed.Id);
        imported.Should().OnlyContain(task => task.ArchivedAt == null && task.DeletedAt == null);
        imported[0].Status.Should().Be(TaskStatusContract.Backlog);
        (await _harness.QueryAsync(new GetTasksQuery(_repository.Id))).Should().HaveCount(2);
    }

    [Fact]
    public async Task Refresh_needs_a_linked_issue()
    {
        var task = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Local", null, null, null, null));

        var act = () => _harness.SendAsync(new RefreshTaskFromIssueCommand(task.Id, task.Revision));

        (await act.Should().ThrowAsync<TaskNoIssueException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskNoIssue);
    }

    [Fact]
    public async Task An_existing_task_can_be_linked_to_an_issue_once()
    {
        var task = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Local", "Keep me", null, null, null));
        var other = await _harness.SendAsync(new CreateTaskCommand(_repository.Id, "Other", null, null, null, null));

        var linked = await _harness.SendAsync(new LinkTaskIssueCommand(task.Id, 8));
        var taken = () => _harness.SendAsync(new LinkTaskIssueCommand(other.Id, 8));
        var missing = () => _harness.SendAsync(new LinkTaskIssueCommand(other.Id, 99));

        linked.Issue.Should().Be(new TaskIssueContract(8, "https://github.com/o/r/issues/8"));
        linked.Title.Should().Be("Local");
        linked.Description.Should().Be("Keep me");
        (await taken.Should().ThrowAsync<TaskIssueTakenException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskIssueTaken);
        (await missing.Should().ThrowAsync<TaskIssueNotFoundException>()).Which.ErrorCode.Should().Be(ErrorCodes.TaskIssueNotFound);
        (await _harness.QueryAsync(new GetRepositoryIssuesQuery(_repository.Id))).Single(issue => issue.Number == 8).Imported.Should().BeTrue();
    }

    [Fact]
    public async Task Pull_request_of_a_lane_whose_task_has_an_issue_closes_the_issue()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        world.GitHub.WithIssue(Issue(42, "Feature", "", "enhancement"));
        var repository = await world.RegisterAsync();
        await world.Harness.SendAsync(new AddTaskPrefixCommand(repository.Id, "WEB"));
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var path = lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };
        var task = (await world.Harness.SendAsync(new ImportIssuesCommand(repository.Id, [42])))[0];
        await world.Harness.SendAsync(new LinkTaskLaneCommand(task.Id, lane.Id));

        await world.Harness.SendAsync(new CreatePullRequestCommand(repository.Id, lane.Id, "Feature", "Adds it.", false, true));

        world.GitHub.Created.Should().ContainSingle().Which.Body.Should().Be("Adds it.\n\nCloses #42");
    }

    [Fact]
    public async Task Pull_request_of_a_lane_with_several_tasks_closes_every_issue_not_yet_referenced()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        world.GitHub.WithIssue(Issue(42, "Feature", "", "enhancement")).WithIssue(Issue(43, "Other", "", "enhancement")).WithIssue(Issue(44, "Third", "", "enhancement"));
        var repository = await world.RegisterAsync();
        await world.Harness.SendAsync(new AddTaskPrefixCommand(repository.Id, "WEB"));
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var path = lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };
        var tasks = await world.Harness.SendAsync(new ImportIssuesCommand(repository.Id, [42, 43, 44]));
        await world.Harness.SendAsync(new StartTaskLaneCommand([tasks[0].Id, tasks[1].Id, tasks[2].Id], null, null, null, null, null, LaneId: lane.Id, StartAgent: false));

        await world.Harness.SendAsync(new CreatePullRequestCommand(repository.Id, lane.Id, "Feature", "Adds it. Closes #43", false, true));

        world.GitHub.Created.Should().ContainSingle().Which.Body.Should().Be("Adds it. Closes #43\n\nCloses #42\nCloses #44");
    }

    [Fact]
    public async Task Closing_references_follow_the_order_the_tasks_were_started_in()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        world.GitHub.WithIssue(Issue(42, "Feature", "", "enhancement")).WithIssue(Issue(43, "Other", "", "enhancement")).WithIssue(Issue(44, "Third", "", "enhancement"));
        var repository = await world.RegisterAsync();
        await world.Harness.SendAsync(new AddTaskPrefixCommand(repository.Id, "WEB"));
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var path = lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };
        var tasks = await world.Harness.SendAsync(new ImportIssuesCommand(repository.Id, [42, 43, 44]));
        var requested = tasks.OrderByDescending(task => task.Id).ToList();
        await world.Harness.SendAsync(new StartTaskLaneCommand([.. requested.Select(task => task.Id)], null, null, null, null, null, LaneId: lane.Id, StartAgent: false));

        await world.Harness.SendAsync(new CreatePullRequestCommand(repository.Id, lane.Id, "Feature", "Adds it.", false, true));

        world.GitHub.Created.Should().ContainSingle().Which.Body.Should().Be("Adds it.\n\n" + string.Join('\n', requested.Select(task => $"Closes #{task.Issue!.Number}")));
    }

    private static GitHubIssue Issue(int number, string title, string body, params string[] labels) =>
        new($"node-{number}", number, title, body, $"https://github.com/o/r/issues/{number}", labels);
}
