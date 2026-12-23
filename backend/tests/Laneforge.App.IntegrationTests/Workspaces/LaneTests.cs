using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Workspaces.Lanes.Archive;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.List;
using Laneforge.App.Workspaces.Lanes.Rename;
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
    public async Task Create_with_a_taken_name_gets_a_numbered_branch_and_worktree()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var first = await world.CreateLaneAsync(repository.Id, "feature");

        var second = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", null));

        second.Name.Should().Be("feature");
        second.Branch.Should().Be("lf/feature-2");
        second.WorktreePath.Should().NotBe(first.WorktreePath);
        Path.GetFileName(second.WorktreePath).Should().Be("feature-2");
    }

    [Fact]
    public async Task Create_derives_the_branch_from_a_free_name()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "  Auth: session refactor (Größe) ", null));

        lane.Name.Should().Be("Auth: session refactor (Größe)");
        lane.Branch.Should().Be("lf/auth-session-refactor-grosse");
        Path.GetFileName(lane.WorktreePath).Should().Be("auth-session-refactor-grosse");
    }

    [Fact]
    public async Task Create_with_a_chosen_branch_uses_it_and_names_the_folder_after_it()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "Login fix", null, "feature/login"));

        lane.Name.Should().Be("Login fix");
        lane.Branch.Should().Be("feature/login");
        Path.GetFileName(lane.WorktreePath).Should().Be("feature-login");
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("a..b")]
    [InlineData("ends/")]
    public async Task Create_with_an_invalid_branch_is_a_branch_field_error(string branch)
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "Login fix", null, branch));

        (await act.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("branch");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("line\nbreak")]
    public async Task Create_with_an_invalid_name_is_a_name_field_error(string name)
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, name, null));

        (await act.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("name");
    }

    [Fact]
    public async Task Rename_changes_only_the_name()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var renamed = await world.Harness.SendAsync(new RenameLaneCommand(repository.Id, lane.Id, "  Better name  "));

        renamed.Name.Should().Be("Better name");
        renamed.Branch.Should().Be(lane.Branch);
        renamed.WorktreePath.Should().Be(lane.WorktreePath);
        (await world.Harness.QueryAsync(new GetLanesQuery(repository.Id))).Should().Contain(item => item.Id == lane.Id && item.Name == "Better name" && item.Branch == "lf/feature");
        world.Git.State.Worktrees[world.RepositoryPath].Should().Contain(worktree => worktree.Branch == "lf/feature");
    }

    [Fact]
    public async Task Rename_rejects_an_invalid_name()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var act = () => world.Harness.SendAsync(new RenameLaneCommand(repository.Id, lane.Id, new string('a', 81)));

        (await act.Should().ThrowAsync<ValidationException>()).Which.FieldErrors.Should().ContainKey("name");
    }

    [Fact]
    public async Task The_main_lane_cannot_be_renamed()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new RenameLaneCommand(repository.Id, repository.MainLaneId, "Other"));

        (await act.Should().ThrowAsync<LaneMainNotRenamableException>()).Which.ErrorCode.Should().Be(ErrorCodes.LaneMainNotRenamable);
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
