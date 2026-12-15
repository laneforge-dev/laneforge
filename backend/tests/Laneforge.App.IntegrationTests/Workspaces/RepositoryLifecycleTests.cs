using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.IntegrationTests.Workspaces.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Initialize;
using Laneforge.App.Workspaces.Repositories.Register;
using Laneforge.App.Workspaces.Repositories.Remove;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Commands;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Workspaces;

public sealed class RepositoryLifecycleTests
{
    [Fact]
    public async Task Concurrent_registers_of_the_same_path_add_one_repository()
    {
        await using var world = await WorkspaceWorld.CreateAsync();

        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => world.Harness.SendAsync(new RegisterRepositoryCommand(world.RepositoryPath, null))));

        results.Count(result => result.Added).Should().Be(1);
        results.Select(result => result.Repository.Id).Distinct().Should().ContainSingle();
        (await world.Harness.LoadAsync((store, token) => store.Repositories.CountAsync(token))).Should().Be(1);
        (await world.Harness.LoadAsync((store, token) => store.Lanes.Where(lane => lane.Kind == LaneKind.Main).CountAsync(token))).Should().Be(1);
    }

    [Fact]
    public async Task Initialize_adds_the_repository_and_its_main_lane_in_one_commit()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var path = Path.Combine(world.Root, "fresh");
        Directory.CreateDirectory(path);

        var repository = await world.Harness.SendAsync(new InitializeRepositoryCommand(path));

        repository.Path.Should().Be(path);
        world.Git.State.Calls.Should().ContainSingle(call => call.Command == GitCommand.Init).Which.InTransaction.Should().BeTrue();
        world.Git.Undone.Should().BeEmpty();
        var main = await world.Harness.LoadAsync((store, token) => store.Lanes.Where(lane => lane.RepositoryId == repository.Id).ToListAsync(token));
        main.Should().ContainSingle().Which.Id.Should().Be(repository.MainLaneId);
        main[0].WorktreePath.Should().Be(path);
    }

    [Fact]
    public async Task A_failing_store_commit_undoes_the_init_and_adds_no_rows()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var path = Path.Combine(world.Root, "fresh");
        Directory.CreateDirectory(path);
        using (var connection = Database.Open(world.Harness.DataRoot))
        {
            connection.Execute("CREATE TRIGGER block_lane_insert BEFORE INSERT ON lanes BEGIN SELECT RAISE(ABORT, 'lane insert blocked'); END;");
        }

        var act = () => world.Harness.SendAsync(new InitializeRepositoryCommand(path));

        await act.Should().ThrowAsync<LaneforgeException>();
        world.Git.Undone.Select(entry => entry.Command).Should().Contain(GitCommand.Init);
        (await world.Harness.LoadAsync((store, token) => store.Repositories.CountAsync(token))).Should().Be(0);
        (await world.Harness.LoadAsync((store, token) => store.Lanes.CountAsync(token))).Should().Be(0);
    }

    [Fact]
    public async Task Remove_stops_live_runs_soft_deletes_rows_and_keeps_costs_and_worktrees()
    {
        var agent = FakeAgent.Exclusive();
        await using var world = await WorkspaceWorld.CreateAsync(builder => builder.WithFakeAgent(agent));
        var repository = await world.RegisterAsync();
        var lane = await world.CreateLaneAsync(repository.Id, "feature");
        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, lane.Id, "work", null, null, null, []));
        var live = world.Harness.Services.GetRequiredService<LiveSessions>();
        live.IsLive(started.Id).Should().BeTrue();
        var session = await world.Harness.SessionAsync(started.Id);
        await world.Harness.CommitAsync(work => work.Store.CostRecords.Add(Seed.Cost(session, 1)));

        await world.Harness.SendAsync(new RemoveRepositoryCommand(repository.Id));

        await Eventually.UntilAsync(() => !live.IsLive(started.Id), cancellationToken: TestContext.Current.CancellationToken);
        agent.Sessions.Created.Should().ContainSingle().Which.Stopped.Should().BeTrue();
        var repositoryRow = await world.Harness.LoadAsync((store, token) => store.Repositories.FirstOrDefaultAsync(row => row.Id == repository.Id, token));
        repositoryRow!.DeletedAt.Should().NotBeNull();
        var lanes = await world.Harness.LoadAsync((store, token) => store.Lanes.Where(row => row.RepositoryId == repository.Id).ToListAsync(token));
        lanes.Should().HaveCount(2).And.OnlyContain(row => row.Status == LaneStatus.Deleted && row.DeletedAt != null);
        (await world.Harness.SessionAsync(started.Id)).DeletedAt.Should().NotBeNull();
        (await world.Harness.LoadAsync((store, token) => store.CostRecords.Where(cost => cost.SessionId == started.Id).CountAsync(token))).Should().Be(1);
        Directory.Exists(lane.WorktreePath).Should().BeTrue();
        world.Git.State.Worktrees[world.RepositoryPath].Should().Contain(worktree => worktree.Path == lane.WorktreePath);
        world.Git.State.Calls.Should().NotContain(call => call.Command == GitCommand.WorktreeRemove || call.Command == GitCommand.BranchDelete);
    }

    [Fact]
    public async Task Registering_a_removed_path_again_creates_a_new_repository()
    {
        await using var world = await WorkspaceWorld.CreateAsync();
        var first = await world.RegisterAsync();
        await world.Harness.SendAsync(new RemoveRepositoryCommand(first.Id));

        var again = await world.Harness.SendAsync(new RegisterRepositoryCommand(world.RepositoryPath, null));

        again.Added.Should().BeTrue();
        again.Repository.Id.Should().NotBe(first.Id);
        again.Repository.MainLaneId.Should().NotBe(first.MainLaneId);
    }
}
