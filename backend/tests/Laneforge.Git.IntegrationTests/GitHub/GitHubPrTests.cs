namespace Laneforge.Git.IntegrationTests.GitHub;

public sealed class GitHubPrTests : GitHubTestBase
{
    [Fact]
    public async Task View_maps_state_checks_review_and_mergeable()
    {
        State.WithPullRequest("feature", PullRequestJson(7, "OPEN", "APPROVED", "CONFLICTING", """[{"status":"COMPLETED","conclusion":"FAILURE"}]"""));

        var pr = await GitHubRepo.Pr.ViewForBranchAsync("feature", Token);

        pr.Should().Be(new GitHubPullRequest(7, "Lane", "https://github.com/laneforge-dev/sample/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Failing, GitHubReview.Approved, false));
    }

    [Fact]
    public async Task Pending_and_passing_checks()
    {
        State.WithPullRequest("pending", PullRequestJson(1, "OPEN", checks: """[{"status":"IN_PROGRESS","conclusion":null},{"status":"COMPLETED","conclusion":"SUCCESS"}]"""));
        State.WithPullRequest("passing", PullRequestJson(2, "MERGED", checks: """[{"status":"COMPLETED","conclusion":"SUCCESS"}]"""));

        (await GitHubRepo.Pr.ViewForBranchAsync("pending", Token))!.Checks.Should().Be(GitHubChecks.Pending);
        var merged = await GitHubRepo.Pr.ViewForBranchAsync("passing", Token);
        merged!.Checks.Should().Be(GitHubChecks.Passing);
        merged.State.Should().Be(GitHubPullRequestState.Merged);
    }

    [Fact]
    public async Task Status_contexts_and_missing_checks()
    {
        State.WithPullRequest("context-failing", PullRequestJson(4, "OPEN", checks: """[{"status":"COMPLETED","conclusion":"SUCCESS"},{"state":"ERROR"}]"""));
        State.WithPullRequest("context-pending", PullRequestJson(5, "OPEN", checks: """[{"state":"PENDING"},{"state":"SUCCESS"}]"""));
        State.WithPullRequest("no-checks", PullRequestJson(6, "OPEN", checks: "[]"));

        (await GitHubRepo.Pr.ViewForBranchAsync("context-failing", Token))!.Checks.Should().Be(GitHubChecks.Failing);
        (await GitHubRepo.Pr.ViewForBranchAsync("context-pending", Token))!.Checks.Should().Be(GitHubChecks.Pending);
        (await GitHubRepo.Pr.ViewForBranchAsync("no-checks", Token))!.Checks.Should().Be(GitHubChecks.None);
    }

    [Fact]
    public async Task Closed_found_through_list_fallback_and_none()
    {
        State.WithListedPullRequest("closed", "[" + PullRequestJson(3, "CLOSED") + "]");

        (await GitHubRepo.Pr.ViewForBranchAsync("closed", Token))!.State.Should().Be(GitHubPullRequestState.Closed);
        (await GitHubRepo.Pr.ViewForBranchAsync("none", Token)).Should().BeNull();
    }

    [Fact]
    public async Task Create_passes_body_on_stdin()
    {
        var created = await GitHubRepo.Pr.CreateAsync(new GitHubPullRequestCreate("main", "feature", "Title", "Body text", false), Token);

        created.Should().Be(new GitHubPullRequestCreated(42, "https://github.com/laneforge-dev/sample/pull/42", false));
        State.Read("created-body.txt").Should().Be("Body text\n");
    }

    [Fact]
    public async Task Create_returns_existing_open_pull_request()
    {
        State.WithPullRequest("feature", PullRequestJson(9, "OPEN"));

        var created = await GitHubRepo.Pr.CreateAsync(new GitHubPullRequestCreate("main", "feature", "Title", "Body", false), Token);

        created.Should().Be(new GitHubPullRequestCreated(9, "https://github.com/laneforge-dev/sample/pull/9", true));
        State.Read("created-body.txt").Should().BeNull();
    }

    [Fact]
    public async Task Merge_passes_method_flag()
    {
        await GitHubRepo.Pr.MergeAsync(5, GitHubMergeMethod.Squash, Token);

        State.Read("merged.txt").Should().Be("5 --squash");
    }

    [Fact]
    public async Task Signed_out_is_unavailable()
    {
        State.SignedOut();

        var act = () => GitHubRepo.Pr.MergeAsync(5, GitHubMergeMethod.Merge, Token);

        (await act.Should().ThrowAsync<GitHubUnavailableException>()).Which.Access.Availability.Should().Be(GitHubAvailability.SignedOut);
    }

    [Fact]
    public async Task Unknown_number_is_not_found()
    {
        State.WithMissingPullRequest(99);

        var act = () => GitHubRepo.Pr.MergeAsync(99, GitHubMergeMethod.Merge, Token);

        await act.Should().ThrowAsync<GitHubPullRequestNotFoundException>();
    }
}
