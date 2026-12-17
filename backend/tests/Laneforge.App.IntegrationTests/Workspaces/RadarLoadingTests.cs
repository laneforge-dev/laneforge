using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Radar.Get;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Commands;
using Laneforge.Testing.Async;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RadarLoadingTests
{
    [Fact]
    public async Task Every_repository_is_refreshed_in_the_background_after_start()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var first = await world.RegisterAsync();
        var otherPath = Path.Combine(world.Root, "other");
        Directory.CreateDirectory(otherPath);
        world.Git.WithRepository(otherPath);
        var second = (await world.Harness.SendAsync(new RegisterRepositoryCommand(otherPath, null))).Repository;

        await world.RestartAsync();

        var state = world.Harness.Services.GetRequiredService<RadarState>();
        await Eventually.UntilAsync(
            () => state.Find(first.Id) is not null && state.Find(second.Id) is not null,
            cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_lane_that_cannot_be_read_keeps_its_place_and_reports_the_error()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.Harness.Services.GetRequiredService<RadarSignals>().Bump(lane.Id);
        world.Radar.FailLane(lane.Id, new RepositoryFolderNotFoundException(lane.WorktreePath!));

        await world.RestartAsync();
        var broken = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));
        world.Radar.RestoreLane(lane.Id);
        await world.Harness.RefreshRadarAsync(repository.Id);
        var restored = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        broken.Error.Should().BeNull();
        broken.Lanes.Single(item => item.Id == lane.Id).Error!.Text.Should().Contain(lane.WorktreePath);
        broken.Lanes.Where(item => item.Id != lane.Id).Should().OnlyContain(item => item.Error == null);
        restored.Lanes.Single(item => item.Id == lane.Id).Error.Should().BeNull();
    }

    [Fact]
    public async Task A_query_before_the_first_refresh_reports_a_missing_repository_folder()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var state = world.Harness.Services.GetRequiredService<RadarState>();
        await Eventually.UntilAsync(() => state.Find(repository.Id) is not null, cancellationToken: TestContext.Current.CancellationToken);
        state.Forget(repository.Id);
        world.Git.FailNext(GitCommand.ForEachRef, new RepositoryFolderNotFoundException(world.RepositoryPath));

        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Error!.Text.Should().Contain(world.RepositoryPath);
        snapshot.Lanes.Should().BeEmpty();
    }

    [Fact]
    public async Task Output_lanes_are_left_out_of_the_radar()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var output = Seed.Lane(repository.Id, "output", kind: LaneKind.Output);
        output.Branch = "lf/output";
        world.Git.State.Branches[world.RepositoryPath]["lf/output"] = FakeGitState.NewSha();
        await world.Harness.CommitAsync(work => work.Store.Lanes.Add(output));
        world.Harness.Services.GetRequiredService<RadarSignals>().Bump(lane.Id);

        await world.Harness.RefreshRadarAsync(repository.Id);
        var snapshot = await world.Harness.QueryAsync(new GetRadarQuery(repository.Id));

        snapshot.Lanes.Select(item => item.Id).Should().Contain(lane.Id).And.NotContain(output.Id);
        world.Radar.Reads.Should().NotContain(query => query.Key == output.Id.ToString("N"));
    }
}
