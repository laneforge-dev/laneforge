using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Lanes.Archive;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.List;
using Laneforge.App.Workspaces.Lanes.Unarchive;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.App.Mediator;
using Laneforge.Git.Exceptions;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneTests
{
    [Fact]
    public async Task Create_adds_a_worktree_on_a_prefixed_branch()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        lane.Kind.Should().Be(LaneKind.Branch);
        lane.Branch.Should().Be("lf/feature");
        world.Git.State.Worktrees[world.RepositoryPath].Should().Contain(worktree => worktree.Branch == "lf/feature");
        (await world.Harness.QueryAsync(new GetLanesQuery(repository.Id))).Select(item => item.Name).Should().Contain("feature");
    }

    [Fact]
    public async Task Create_with_a_taken_name_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        await world.CreateLaneAsync(repository.Id, "feature");

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", null));

        await act.Should().ThrowAsync<LaneAlreadyExistsException>();
    }

    [Fact]
    public async Task Archive_and_unarchive_toggle_the_archive_time()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var archived = await world.Harness.SendAsync(new ArchiveLaneCommand(repository.Id, lane.Id));
        var restored = await world.Harness.SendAsync(new UnarchiveLaneCommand(repository.Id, lane.Id));

        archived.ArchivedAt.Should().NotBeNull();
        restored.ArchivedAt.Should().BeNull();
    }

    [Fact]
    public async Task A_lane_named_main_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "main", null));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task A_missing_base_branch_is_rejected()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", "develop"));

        await act.Should().ThrowAsync<BaseBranchNotFoundException>();
    }

    [Fact]
    public async Task The_main_lane_cannot_be_archived()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new ArchiveLaneCommand(repository.Id, repository.MainLaneId));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.Kind.Should().Be(LaneforgeErrorKind.Invalid);
    }
}
