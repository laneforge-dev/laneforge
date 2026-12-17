using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Lanes.Deletions.Cancel;
using Laneforge.App.Workspaces.Lanes.Deletions.Exceptions;
using Laneforge.App.Workspaces.Lanes.Deletions.Request;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Commands;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class LaneDeletionTests
{
    [Fact]
    public async Task Deleting_now_removes_the_worktree_and_marks_the_lane_deleted()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");

        var requested = await world.Harness.SendAsync(new RequestLaneDeletionCommand(repository.Id, lane.Id, LaneDeletionMode.Now, true, false));
        await world.Harness.ProcessDeletionsAsync();

        requested.Status.Should().Be(LaneDeletionStatus.Deleting);
        var row = await world.Harness.LoadAsync((store, token) => store.Lanes.FirstOrDefaultAsync(item => item.Id == lane.Id, token));
        row!.Status.Should().Be(LaneStatus.Deleted);
        world.Git.State.Worktrees[world.RepositoryPath].Should().NotContain(worktree => worktree.Path == lane.WorktreePath);
        world.Git.State.Branches[world.RepositoryPath].Should().NotContainKey("lf/feature");
    }

    [Fact]
    public async Task A_waiting_deletion_can_be_cancelled()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var session = Seed.Session(repository.Id, lane.Id);
        session.Kind = AgentSessionKindContract.Observed;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        await world.Harness.SendAsync(new RequestLaneDeletionCommand(repository.Id, lane.Id, LaneDeletionMode.WhenIdle, true, false));

        await world.Harness.SendAsync(new CancelLaneDeletionCommand(repository.Id, lane.Id));

        (await world.Harness.LoadAsync((store, token) => store.LaneDeletions.AnyAsync(deletion => deletion.LaneId == lane.Id, token))).Should().BeFalse();
    }

    [Fact]
    public async Task A_started_deletion_cannot_be_cancelled()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        world.Git.HoldNext(GitCommand.WorktreeRemove, new TaskCompletionSource().Task);
        await world.Harness.SendAsync(new RequestLaneDeletionCommand(repository.Id, lane.Id, LaneDeletionMode.Now, true, false));

        var act = () => world.Harness.SendAsync(new CancelLaneDeletionCommand(repository.Id, lane.Id));

        await act.Should().ThrowAsync<LaneDeletionNotCancellableException>();
    }

    [Fact]
    public async Task The_main_lane_cannot_be_deleted()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var repository = await world.RegisterAsync();

        var act = () => world.Harness.SendAsync(new RequestLaneDeletionCommand(repository.Id, repository.MainLaneId, LaneDeletionMode.Now, true, false));

        await act.Should().ThrowAsync<LaneDeletionMainLaneException>();
    }
}
