using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class PullRequestCreateTests
{
    [Fact]
    public async Task A_ready_lane_is_pushed_and_its_pull_request_created()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);

        var response = await world.Harness.SendAsync(Create(target));

        response.Url.Should().StartWith("https://github.com/");
        world.Git.State.Calls.Should().Contain(call => call.Path == target.Lane.WorktreePath && call.Command == GitCommand.Push);
        world.GitHub.Created.Should().ContainSingle().Which.HeadBranch.Should().Be("lf/feature");
    }

    [Fact]
    public async Task Uncommitted_changes_are_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.State.Statuses[target.Lane.WorktreePath!] = LaneStatuses.Clean("lf/feature", null) with { Uncommitted = [new GitFileChange("a.txt", GitChangeKind.Modified)] };

        await ExpectAsync(world, target, LaneforgeErrorKind.Conflict, "PullRequest.WorkingTreeDirty");
    }

    [Fact]
    public async Task A_worktree_on_another_branch_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.State.Statuses[target.Lane.WorktreePath!] = LaneStatuses.Clean("other", null);

        await ExpectAsync(world, target, LaneforgeErrorKind.Conflict, "PullRequest.BranchInvalid");
    }

    [Fact]
    public async Task A_branch_without_commits_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.State.Divergences[target.Lane.WorktreePath!] = new GitDivergence(0, 0);

        await ExpectAsync(world, target, LaneforgeErrorKind.Conflict, "PullRequest.NoCommits");
    }

    [Theory]
    [InlineData(GitHubAvailability.CliMissing)]
    [InlineData(GitHubAvailability.SignedOut)]
    [InlineData(GitHubAvailability.NoGitHubRemote)]
    public async Task An_unavailable_github_is_rejected_before_pushing(GitHubAvailability availability)
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.GitHub.Access = new GitHubAccess(availability, null, null, "GitHub is not usable.");

        await ExpectAsync(world, target, LaneforgeErrorKind.Unavailable, "GitHub.Unavailable");
    }

    [Fact]
    public async Task A_missing_remote_base_branch_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.State.RemoteBranches[target.Lane.WorktreePath!].Clear();

        await ExpectAsync(world, target, LaneforgeErrorKind.Conflict, "PullRequest.BaseBranchUnavailable");
    }

    [Fact]
    public async Task A_rejected_push_is_a_conflict()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.FailNext(GitCommand.Push, new GitPushRejectedException("origin", "lf/feature", "non-fast-forward"));

        await ExpectAsync(world, target, LaneforgeErrorKind.Conflict, "Git.PushRejected", pushed: true);
    }

    [Fact]
    public async Task An_unreachable_remote_is_unavailable()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.Git.FailNext(GitCommand.Push, new GitRemoteUnavailableException("origin", "could not resolve host"));

        await ExpectAsync(world, target, LaneforgeErrorKind.Unavailable, "Git.RemoteUnavailable", pushed: true);
    }

    [Fact]
    public async Task A_failing_gh_command_is_failed()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var target = await ReadyAsync(world);
        world.GitHub.FailNextCreate(new GitHubCommandException(GhCommand.PrCreate, 1, "boom"));

        await ExpectAsync(world, target, LaneforgeErrorKind.Failed, "GitHub.CommandFailed", pushed: true);
    }

    private static async Task ExpectAsync(WorkspaceWorld world, LaneWorld target, LaneforgeErrorKind kind, string code, bool pushed = false)
    {
        var act = () => world.Harness.SendAsync(Create(target));

        var error = (await act.Should().ThrowAsync<LaneforgeException>()).Which;
        error.Kind.Should().Be(kind);
        error.ErrorCode.Should().Be(code);
        world.GitHub.Created.Should().BeEmpty();
        world.Git.State.Calls.Any(call => call.Command == GitCommand.Push).Should().Be(pushed);
    }

    private static CreatePullRequestCommand Create(LaneWorld target) =>
        new(target.Repository.Id, target.Lane.Id, "Feature", "", false, true);

    private static async Task<LaneWorld> ReadyAsync(WorkspaceWorld world)
    {
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var path = lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };
        return new LaneWorld(repository, lane);
    }
}
