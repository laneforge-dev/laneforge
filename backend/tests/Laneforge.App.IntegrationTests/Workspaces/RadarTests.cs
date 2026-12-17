using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Radar.Get;
using Laneforge.Contracts.Events;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarTests
{
    [Fact]
    public async Task Two_lanes_changing_the_same_file_show_an_overlap()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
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
    public async Task Unchanged_heads_reuse_the_cached_lane_changes()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        await world.CreateLaneAsync(repository.Id, "first");
        await world.Harness.RefreshRadarAsync(repository.Id);
        var reads = world.Radar.Reads.Count;

        await world.Harness.RefreshRadarAsync(repository.Id);

        world.Radar.Reads.Count.Should().Be(reads);
    }

    [Fact]
    public async Task A_bumped_lane_is_the_only_one_read_again()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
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
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath].Remove("main");

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Error.Should().BeEquivalentTo(new { Code = "Radar.BaseBranchNotFound", Values = new Dictionary<string, string> { ["branch"] = "main" } });
    }

    [Fact]
    public async Task A_removed_repository_has_no_radar()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        await world.Harness.RefreshRadarAsync(repository.Id);

        await world.Harness.SendAsync(new RemoveRepositoryCommand(repository.Id));
        var act = () => world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        await act.Should().ThrowAsync<RepositoryNotFoundException>();
    }
}
