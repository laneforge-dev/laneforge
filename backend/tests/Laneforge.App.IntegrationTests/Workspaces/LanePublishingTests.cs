using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Mediator;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Archive;
using Laneforge.App.Workspaces.Lanes.Create;
using Laneforge.App.Workspaces.Lanes.Deletions.Request;
using Laneforge.App.Workspaces.Lanes.Exceptions;
using Laneforge.App.Workspaces.Lanes.List;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Publishing;
using Laneforge.App.Workspaces.Lanes.Unarchive;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Commands;
using Laneforge.Testing.Async;
using Laneforge.Testing.Events;
using Laneforge.Testing.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LanePublishingTests
{
    [Fact]
    public async Task A_deferred_finalize_hides_the_lane_until_the_publisher_finishes_it()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.FailFinalize(new InvalidOperationException("finalize failed"));

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", null));

        var pending = (await act.Should().ThrowAsync<LanePublishPendingException>()).Which;
        pending.Kind.Should().Be(LaneforgeErrorKind.Unavailable);
        pending.ErrorCode.Should().Be(ErrorCodes.OperationPending);
        (await world.Harness.QueryAsync(new GetLanesQuery(repository.Id))).Select(lane => lane.Name).Should().NotContain("feature");
        (await LaneAsync(world, pending.LaneId)).Status.Should().Be(LaneStatus.Publishing);

        world.Git.FailFinalize(null);
        await world.Harness.RecoverAsync();
        await using (var scope = world.Harness.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<LanePublisher>().RunAsync(TestContext.Current.CancellationToken);
        }

        (await LaneAsync(world, pending.LaneId)).Status.Should().Be(LaneStatus.Ready);
        (await world.Harness.QueryAsync(new GetLanesQuery(repository.Id))).Select(lane => lane.Name).Should().Contain("feature");
        await Eventually.UntilAsync(() => Published(world, updated => updated.Snapshot.Lanes.Any(lane => lane.Id == pending.LaneId)), cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_derived_branch_skips_an_existing_git_branch()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath]["lf/feature"] = FakeGitState.NewSha();

        var lane = await world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "Feature", null));

        lane.Name.Should().Be("Feature");
        lane.Branch.Should().Be("lf/feature-2");
    }

    [Fact]
    public async Task A_chosen_branch_that_exists_in_git_is_a_branch_field_error()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.State.Branches[world.RepositoryPath]["feature/taken"] = FakeGitState.NewSha();

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "Feature", null, "feature/taken"));

        var error = (await act.Should().ThrowAsync<ValidationException>()).Which;
        error.FieldErrors.Should().ContainKey("branch").WhoseValue.Should().ContainSingle("A branch with this name already exists.");
        error.Fields.Should().ContainSingle().Which.Code.Should().Be(TextCodes.ValidationBranchTaken);
        (await LanesAsync(world, repository.Id)).Should().ContainSingle(lane => lane.Kind == LaneKind.Main);
    }

    [Fact]
    public async Task A_branch_created_while_the_lane_is_created_is_a_lane_that_already_exists()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.FailNext(GitCommand.WorktreeAdd, new GitBranchExistsException("lf/feature"));

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", null));

        (await act.Should().ThrowAsync<LaneAlreadyExistsException>()).Which.ErrorCode.Should().Be("Lane.AlreadyExists");
        (await LanesAsync(world, repository.Id)).Should().ContainSingle(lane => lane.Kind == LaneKind.Main);
    }

    [Fact]
    public async Task A_failing_worktree_add_leaves_no_lane_row()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        world.Git.FailNext(GitCommand.WorktreeAdd, new GitRemoteUnavailableException("origin", "worktree add failed"));

        var act = () => world.Harness.SendAsync(new CreateLaneCommand(repository.Id, "feature", null));

        await act.Should().ThrowAsync<GitRemoteUnavailableException>();
        (await LanesAsync(world, repository.Id)).Should().ContainSingle().Which.Kind.Should().Be(LaneKind.Main);
        world.Harness.OpenOperations().Should().BeEmpty();
    }

    [Fact]
    public async Task Archive_and_unarchive_publish_the_archive_time_in_the_radar()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        await world.Harness.RefreshRadarAsync(repository.Id);

        var archived = await world.Harness.SendAsync(new ArchiveLaneCommand(repository.Id, lane.Id));

        await Eventually.UntilAsync(() => Published(world, updated => updated.Snapshot.Lanes.Any(item => item.Id == lane.Id && item.ArchivedAt == archived.ArchivedAt)),
            cancellationToken: TestContext.Current.CancellationToken);

        world.Harness.Time.Advance(TimeSpan.FromMinutes(1));
        await world.Harness.SendAsync(new UnarchiveLaneCommand(repository.Id, lane.Id));

        await Eventually.UntilAsync(() => LastLane(world, lane.Id) is { ArchivedAt: null }, cancellationToken: TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_name_can_be_used_again_after_its_lane_is_deleted()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var first = await world.CreateLaneAsync(repository.Id, "feature");
        await world.Harness.SendAsync(new RequestLaneDeletionCommand(repository.Id, first.Id, LaneDeletionMode.Now, true, false));
        await world.Harness.ProcessDeletionsAsync();

        var second = await world.CreateLaneAsync(repository.Id, "feature");

        second.Id.Should().NotBe(first.Id);
        second.Branch.Should().Be("lf/feature");
        (await world.Harness.QueryAsync(new GetLanesQuery(repository.Id))).Should().ContainSingle(lane => lane.Name == "feature").Which.Id.Should().Be(second.Id);
    }

    private static Task<LaneRecord> LaneAsync(WorkspaceWorld world, Guid laneId) =>
        world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(lane => lane.Id == laneId, token))!;

    private static Task<IReadOnlyList<LaneRecord>> LanesAsync(WorkspaceWorld world, Guid repositoryId) =>
        world.Harness.LoadAsync((store, token) => store.Lanes.Where(lane => lane.RepositoryId == repositoryId).ToListAsync(token));

    private static bool Published(WorkspaceWorld world, Func<RadarUpdated, bool> predicate) =>
        world.Harness.ClientEvents.Published<RadarUpdated>().Any(predicate);

    private static LaneContract? LastLane(WorkspaceWorld world, Guid laneId) =>
        world.Harness.ClientEvents.Published<RadarUpdated>()
            .LastOrDefault(updated => updated.Snapshot.Lanes.Any(lane => lane.Id == laneId))?
            .Snapshot.Lanes.First(lane => lane.Id == laneId);
}
