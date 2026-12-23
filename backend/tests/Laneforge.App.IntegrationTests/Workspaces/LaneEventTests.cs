using Laneforge.App.Abstraction.Events;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.LaneGit.MergeLocally;
using Laneforge.App.Workspaces.LaneGit.PullRequests;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Create;
using Laneforge.App.Workspaces.LaneGit.PullRequests.Merge;
using Laneforge.App.Workspaces.Lanes.Merged;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.GitHub;
using Laneforge.Git.Models.Status;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneEventTests
{
    private readonly LaneEventLog _log = new();

    [Fact]
    public async Task Merging_locally_raises_one_lane_merged()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);

        await world.Harness.SendAsync(new MergeLaneLocallyCommand(target.Repository.Id, target.Lane.Id));
        await world.Harness.SendAsync(new MergeLaneLocallyCommand(target.Repository.Id, target.Lane.Id));

        _log.Raised.Should().Equal(new LaneMerged(target.Lane.Id));
    }

    [Fact]
    public async Task A_conflicting_local_merge_raises_nothing()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);
        world.Git.State.MergeResults.Enqueue(new GitMergeResult(GitMergeOutcome.Conflicts, ["src/app.cs"], null));

        await world.Harness.SendAsync(new MergeLaneLocallyCommand(target.Repository.Id, target.Lane.Id));

        _log.Raised.Should().BeEmpty();
    }

    [Fact]
    public async Task Merging_a_pull_request_raises_one_lane_merged()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);
        world.GitHub.WithPullRequest("lf/feature", new GitHubPullRequest(7, "Feature", "https://github.com/o/r/pull/7", GitHubPullRequestState.Open, false, GitHubChecks.Passing, GitHubReview.Approved, true));

        await world.Harness.SendAsync(new MergePullRequestCommand(target.Repository.Id, target.Lane.Id, PullRequestMergeMethodContract.Squash, false));

        _log.Raised.Should().Equal(new LaneMerged(target.Lane.Id));
    }

    [Fact]
    public async Task The_merge_recorder_raises_one_lane_merged_per_newly_merged_lane()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);
        var observations = world.Harness.Services.GetRequiredService<LaneMergeObservations>();

        observations.Add(new MergedLane(target.Lane.Id, world.Harness.Time.GetUtcNow()));
        await RecordAsync(world);
        observations.Add(new MergedLane(target.Lane.Id, world.Harness.Time.GetUtcNow()));
        await RecordAsync(world);

        _log.Raised.Should().Equal(new LaneMerged(target.Lane.Id));
    }

    [Fact]
    public async Task Creating_a_pull_request_raises_one_pull_request_opened()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);
        var path = target.Lane.WorktreePath!;
        world.Git.State.Statuses[path] = LaneStatuses.Clean("lf/feature", null);
        world.Git.State.Divergences[path] = new GitDivergence(0, 1);
        world.Git.State.RemoteBranches[path] = new HashSet<string>(StringComparer.Ordinal) { "origin/main" };

        await world.Harness.SendAsync(new CreatePullRequestCommand(target.Repository.Id, target.Lane.Id, "Feature", "", false, true));

        _log.Raised.Should().Equal(new PullRequestOpened(target.Lane.Id));
    }

    [Fact]
    public async Task A_failed_pull_request_creation_raises_nothing()
    {
        await using var world = await CreateWorldAsync();
        var target = await LaneAsync(world);
        world.Git.State.Statuses[target.Lane.WorktreePath!] = LaneStatuses.Clean("other", null);

        var act = () => world.Harness.SendAsync(new CreatePullRequestCommand(target.Repository.Id, target.Lane.Id, "Feature", "", false, true));

        await act.Should().ThrowAsync<LaneforgeException>();
        _log.Raised.Should().BeEmpty();
    }

    private Task<WorkspaceWorld> CreateWorldAsync() =>
        WorkspaceWorld.CreateAsync(builder => builder.WithServices(services => services
            .AddSingleton(_log)
            .AddScoped<IEventHandler<LaneMerged>, LaneEventRecorder>()
            .AddScoped<IEventHandler<PullRequestOpened>, LaneEventRecorder>()));

    private static async Task<LaneWorld> LaneAsync(WorkspaceWorld world)
    {
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        return new LaneWorld(repository, lane);
    }

    private static async Task RecordAsync(WorkspaceWorld world)
    {
        await using var scope = world.Harness.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LaneMergeRecorder>().RunAsync(TestContext.Current.CancellationToken);
    }
}
