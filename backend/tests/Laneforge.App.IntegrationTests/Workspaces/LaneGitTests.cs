using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.LaneGit.Commit;
using Laneforge.App.Workspaces.LaneGit.Exceptions;
using Laneforge.App.Workspaces.LaneGit.MergeLocally;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Merge;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.GitHub;
using Laneforge.App.Workspaces.LaneGit.UpdateFromBase;
using Laneforge.App.Workspaces.Lanes.Files.GetLaneCommitFile;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.LaneGit.Status;
using Laneforge.Git.Exceptions;
using Laneforge.Testing.Git;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneGitTests
{
    [Fact]
    public async Task Commit_records_a_commit_in_the_lane_worktree()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var result = await world.Harness.SendAsync(new CommitLaneChangesCommand(repository.Id, lane.Id, "Fix it", ["src/app.cs"]));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        world.Git.State.Calls.Should().Contain(call => call.Path == lane.WorktreePath && call.Command == GitCommand.Commit);
    }

    [Fact]
    public async Task Git_actions_on_the_main_lane_are_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new CommitLaneChangesCommand(repository.Id, repository.MainLaneId, "Fix it", ["a.txt"]));

        await act.Should().ThrowAsync<LaneGitUnavailableException>();
    }

    [Fact]
    public async Task Merge_locally_records_the_merge_time()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var result = await world.Harness.SendAsync(new MergeLaneLocallyCommand(repository.Id, lane.Id));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.MergedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Pull_request_needs_confirmation()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var act = () => world.Harness.SendAsync(new CreatePullRequestCommand(repository.Id, lane.Id, "Title", "", false, false));

        await act.Should().ThrowAsync<PullRequestConfirmationRequiredException>();
        world.GitHub.Created.Should().BeEmpty();
    }

    [Fact]
    public async Task Merging_a_pull_request_marks_the_lane_merged()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Passing, GitHubReview.Approved, true));

        var result = await world.Harness.SendAsync(new MergePullRequestCommand(repository.Id, lane.Id, PullRequestMergeMethodContract.Squash, false));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        world.GitHub.Merged.Should().Equal(7);
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.MergedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_from_base_with_conflicts_returns_the_files_and_a_resolve_prompt()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.Git.State.MergeResults.Enqueue(new GitMergeResult(GitMergeOutcome.Conflicts, ["src/app.cs"], null));

        var result = await world.Harness.SendAsync(new UpdateLaneFromBaseCommand(repository.Id, lane.Id));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Conflict);
        result.ConflictedFiles.Should().Equal("src/app.cs");
        result.ResolvePrompt.Should().Contain("Merge main into this branch").And.Contain("src/app.cs");
    }

    [Fact]
    public async Task A_lane_created_from_another_branch_keeps_it_as_its_base()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath]["develop"] = FakeGitState.NewSha();
        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", "develop"));
        Directory.CreateDirectory(lane.WorktreePath!);

        var status = await world.Harness.QueryAsync(new GetLaneGitStatusQuery(repository.Id, lane.Id));
        await world.Harness.SendAsync(new UpdateLaneFromBaseCommand(repository.Id, lane.Id));
        await world.Harness.SendAsync(new MergeLaneLocallyCommand(repository.Id, lane.Id));

        lane.BaseBranch.Should().Be("develop");
        status.BaseBranch.Should().Be("develop");
        world.Git.State.LocalMergeBases.Should().OnlyContain(baseBranch => baseBranch == "develop");
        world.Git.State.MergeRequests.Select(request => request.Revision).Should().Equal("develop", "lf/feature");
        world.Git.State.MergeRequests.Select(request => request.Message).Should().Equal("Merge develop into lf/feature", "Merge lf/feature into develop");
    }

    [Fact]
    public async Task A_lane_without_a_chosen_base_follows_the_repository_base()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        lane.BaseBranch.Should().Be("main");
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.BaseBranch.Should().BeNull();
    }

    [Fact]
    public async Task A_failed_remote_branch_delete_still_reports_the_merge()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Passing, GitHubReview.Approved, true));
        world.Git.FailNext(GitCommand.PushDelete, new GitRemoteUnavailableException("origin", "could not resolve host"));

        var result = await world.Harness.SendAsync(new MergePullRequestCommand(repository.Id, lane.Id, PullRequestMergeMethodContract.Squash, true));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        result.Output.Code.Should().Be("LaneGit.PullRequestMergedBranchNotDeleted");
        world.GitHub.Merged.Should().Equal(7);
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.MergedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Merging_a_pull_request_with_failing_checks_is_refused()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Failing, GitHubReview.Approved, true));

        var act = () => world.Harness.SendAsync(new MergePullRequestCommand(repository.Id, lane.Id, PullRequestMergeMethodContract.Squash, false));

        (await act.Should().ThrowAsync<PullRequestChecksFailingException>()).Which.ErrorCode.Should().Be("PullRequest.ChecksFailing");
        world.GitHub.Merged.Should().BeEmpty();
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.MergedAt.Should().BeNull();
    }

    [Fact]
    public async Task Merging_a_pull_request_with_running_checks_is_allowed()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Pending, GitHubReview.Approved, true));

        var result = await world.Harness.SendAsync(new MergePullRequestCommand(repository.Id, lane.Id, PullRequestMergeMethodContract.Squash, false));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        world.GitHub.Merged.Should().Equal(7);
    }

    [Fact]
    public async Task Merging_an_already_merged_pull_request_succeeds_without_merging_again()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Merged, false, GitHubChecks.Passing, GitHubReview.Approved, true));

        var result = await world.Harness.SendAsync(new MergePullRequestCommand(repository.Id, lane.Id, PullRequestMergeMethodContract.Squash, false));

        result.Outcome.Should().Be(LaneGitOutcomeContract.Succeeded);
        world.GitHub.Merged.Should().BeEmpty();
    }

    [Fact]
    public async Task A_missing_commit_is_a_revision_not_found()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var act = () => world.Harness.QueryAsync(new GetLaneCommitFileQuery(repository.Id, lane.Id, new string('a', 40), "src/app.cs"));

        (await act.Should().ThrowAsync<LaneRevisionNotFoundException>()).Which.ErrorCode.Should().Be("Lane.RevisionNotFound");
    }
}
