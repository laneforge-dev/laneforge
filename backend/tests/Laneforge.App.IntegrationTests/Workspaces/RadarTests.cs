using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Radar.Get;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarTests
{
    [Fact]
    public async Task Two_lanes_changing_the_same_file_show_an_overlap()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var first = await world.CreateLaneAsync(repository.Id, "first");
        var second = await world.CreateLaneAsync(repository.Id, "second");
        world.Radar
            .WithLaneFiles(first.Id, new RadarChangedFile("src/app.cs", GitChangeKind.Modified, true, false, 3, 1))
            .WithLaneFiles(second.Id, new RadarChangedFile("src/app.cs", GitChangeKind.Modified, false, true, 1, 0));
        var signals = world.Harness.Services.GetRequiredService<RadarSignals>();
        signals.Bump(first.Id);
        signals.Bump(second.Id);

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Overlaps.Should().ContainSingle().Which.Path.Should().Be("src/app.cs");
        snapshot.Overlaps[0].Lanes.Select(lane => lane.LaneId).Should().BeEquivalentTo([first.Id, second.Id]);
        await Eventually.UntilAsync(
            () => world.Harness.ClientEvents.Published<RadarUpdated>().Any(updated => updated.RepositoryId == repository.Id),
            cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_lane_is_compared_with_its_own_base_branch()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var developHead = FakeGitState.NewSha();
        world.Git.State.Branches[world.RepositoryPath]["develop"] = developHead;
        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", "develop"));

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        world.Radar.Reads.Should().Contain(read => read.Key == lane.Id.ToString("N") && read.BaseCommit == developHead);
        var radarLane = snapshot.Lanes.Single(item => item.Id == lane.Id);
        radarLane.BaseBranch.Should().Be("develop");
        radarLane.Error.Should().BeNull();
    }

    [Fact]
    public async Task A_lane_whose_base_branch_is_gone_reports_it()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath]["develop"] = FakeGitState.NewSha();
        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", "develop"));
        world.Git.State.Branches[world.RepositoryPath].Remove("develop");

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Lanes.Single(item => item.Id == lane.Id).Error!.Code.Should().Be("Radar.BaseBranchNotFound");
    }

    [Fact]
    public async Task Unchanged_heads_reuse_the_cached_lane_changes()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        await world.CreateLaneAsync(repository.Id, "first");
        await world.Harness.RefreshRadarAsync(repository.Id);
        var reads = world.Radar.Reads.Count;

        await world.Harness.RefreshRadarAsync(repository.Id);

        world.Radar.Reads.Count.Should().Be(reads);
    }

    [Fact]
    public async Task A_lane_reports_how_far_it_is_behind_after_its_base_branch_moved()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");
        await world.Harness.RefreshRadarAsync(repository.Id);
        world.Radar.WithLaneBehind(lane.Id, 2);
        world.Git.State.Branches[world.RepositoryPath]["main"] = FakeGitState.NewSha();

        await world.Harness.RefreshRadarAsync(repository.Id);
        var moved = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));
        var reads = world.Radar.Reads.Count;
        await world.Harness.RefreshRadarAsync(repository.Id);

        moved.Lanes.Single(item => item.Id == lane.Id).BehindBy.Should().Be(2);
        world.Radar.Reads.Count.Should().Be(reads);
    }

    [Fact]
    public async Task A_lane_in_a_merge_reports_it_and_is_read_again_until_the_merge_ends()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");
        world.Radar.WithLaneOperation(lane.Id, GitOperationKind.Merge, 2);

        await world.Harness.RefreshRadarAsync(repository.Id);
        var merging = (await world.Harness.QueryAsync(new GetRadarQuery(repository.Id))).Lanes.Single(item => item.Id == lane.Id);
        var reads = world.Radar.Reads.Count;
        world.Radar.WithLaneOperation(lane.Id, GitOperationKind.None, 0);
        await world.Harness.RefreshRadarAsync(repository.Id);
        var settled = (await world.Harness.QueryAsync(new GetRadarQuery(repository.Id))).Lanes.Single(item => item.Id == lane.Id);

        merging.Operation.Should().Be(LaneGitOperationContract.Merge);
        merging.ConflictCount.Should().Be(2);
        world.Radar.Reads.Count.Should().BeGreaterThan(reads);
        settled.Operation.Should().Be(LaneGitOperationContract.None);
        settled.ConflictCount.Should().Be(0);
    }

    [Fact]
    public async Task A_lane_behind_its_base_reports_the_files_a_merge_would_conflict_on()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");
        var head = world.Git.State.Branches[world.RepositoryPath][lane.Branch!];
        world.Radar.WithLaneBehind(lane.Id, 2).WithBaseConflicts(head, "src/app.cs", "README.md");

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        var radarLane = snapshot.Lanes.Single(item => item.Id == lane.Id);
        radarLane.BaseConflictFiles.Should().Equal("src/app.cs", "README.md");
        radarLane.Operation.Should().Be(LaneGitOperationContract.None);
    }

    [Fact]
    public async Task Base_conflicts_are_cached_by_head_and_base_commit()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");
        var head = world.Git.State.Branches[world.RepositoryPath][lane.Branch!];
        world.Radar.WithLaneBehind(lane.Id, 1).WithBaseConflicts(head, "src/app.cs");
        await world.Harness.RefreshRadarAsync(repository.Id);
        await world.Harness.RefreshRadarAsync(repository.Id);
        var reads = world.Radar.BaseConflictReads.Count;

        world.Harness.Services.GetRequiredService<RadarSignals>().Bump(lane.Id);
        await world.Harness.RefreshRadarAsync(repository.Id);

        reads.Should().BeGreaterThan(0);
        world.Radar.BaseConflictReads.Count.Should().Be(reads);
    }

    [Fact]
    public async Task A_lane_that_is_not_behind_its_base_is_not_checked_for_conflicts()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        world.Radar.BaseConflictReads.Should().BeEmpty();
        snapshot.Lanes.Single(item => item.Id == lane.Id).BaseConflictFiles.Should().BeEmpty();
    }

    [Fact]
    public async Task A_lane_in_a_merge_is_not_checked_for_base_conflicts()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "first");
        world.Radar.WithLaneBehind(lane.Id, 1).WithLaneOperation(lane.Id, GitOperationKind.Merge, 1);

        await world.Harness.RefreshRadarAsync(repository.Id);

        world.Radar.BaseConflictReads.Should().BeEmpty();
    }

    [Fact]
    public async Task A_bumped_lane_is_the_only_one_read_again()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        var first = await world.CreateLaneAsync(repository.Id, "first");
        await world.CreateLaneAsync(repository.Id, "second");
        await world.Harness.RefreshRadarAsync(repository.Id);
        await world.Harness.RefreshRadarAsync(repository.Id);
        var reads = world.Radar.Reads.Count;

        world.Harness.Services.GetRequiredService<RadarSignals>().Bump(first.Id);
        await world.Harness.RefreshRadarAsync(repository.Id);

        world.Radar.Reads.Skip(reads).Select(query => query.Key).Should().NotBeEmpty().And.OnlyContain(key => key == first.Id.ToString("N"));
    }

    [Fact]
    public async Task A_missing_base_branch_gives_a_snapshot_with_an_error()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath].Remove("main");

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Error.Should().BeEquivalentTo(new { Code = "Radar.BaseBranchNotFound", Values = new Dictionary<string, string> { ["branch"] = "main" } });
    }

    [Fact]
    public async Task A_removed_repository_has_no_radar()
    {
        await using var world = await CreateWorldAsync();
        var repository = await world.RegisterAsync();
        await world.Harness.RefreshRadarAsync(repository.Id);

        await world.Harness.SendAsync(new RemoveRepositoryCommand(repository.Id));
        var act = () => world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        await act.Should().ThrowAsync<RepositoryNotFoundException>();
    }

    private static Task<WorkspaceWorld> CreateWorldAsync() => WorkspaceWorld.CreateAsync(builder => builder.WithoutRadarRefreshJob());
}
