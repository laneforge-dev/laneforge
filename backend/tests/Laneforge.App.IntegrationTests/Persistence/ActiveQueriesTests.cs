using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Testing.Hosting;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class ActiveQueriesTests : IAsyncLifetime
{
    private AppHarness _harness = null!;

    public async ValueTask InitializeAsync()
    {
        _harness = AppHarness.Create().Build();
        await _harness.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await _harness.DisposeAsync();

    [Fact]
    public async Task Active_hides_deleted_and_transient_rows()
    {
        var repository = Seed.Repository();
        var deletedRepository = Seed.Repository("/old");
        deletedRepository.DeletedAt = Seed.Now;
        var ready = Seed.Lane(repository.Id, "ready");
        var session = Seed.Session(repository.Id, ready.Id);
        var deletedSession = Seed.Session(repository.Id, ready.Id);
        deletedSession.DeletedAt = Seed.Now;
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Repositories.Add(deletedRepository);
            work.Store.Lanes.Add(ready);
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "publishing", LaneStatus.Publishing));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "deleting", LaneStatus.Deleting));
            work.Store.Lanes.Add(Seed.Lane(repository.Id, "deleted", LaneStatus.Deleted));
            work.Store.AgentSessions.Add(session);
            work.Store.AgentSessions.Add(deletedSession);
        });

        (await _harness.ReadAsync(store => store.Repositories.Active().Select(r => r.Id).ToList())).Should().Equal(repository.Id);
        (await _harness.ReadAsync(store => store.Lanes.Active().Select(l => l.Id).ToList())).Should().Equal(ready.Id);
        (await _harness.ReadAsync(store => store.AgentSessions.Active().Select(s => s.Id).ToList())).Should().Equal(session.Id);
    }

    [Fact]
    public async Task Soft_deleted_repository_path_can_be_registered_again()
    {
        var old = Seed.Repository("/repo");
        old.DeletedAt = Seed.Now;
        await _harness.CommitAsync(work => work.Store.Repositories.Add(old));

        await _harness.CommitAsync(work => work.Store.Repositories.Add(Seed.Repository("/repo")));

        (await _harness.ReadAsync(store => store.Repositories.Count())).Should().Be(2);
    }

    [Fact]
    public async Task Deleting_a_repository_with_lanes_fails()
    {
        var repository = Seed.Repository();
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(Seed.Lane(repository.Id));
        });

        var act = () => _harness.CommitAsync(work => work.Store.Repositories.Remove(repository));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreInvalidReference);
    }

    [Fact]
    public async Task Deleting_a_session_with_cost_rows_fails()
    {
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);
        var session = Seed.Session(repository.Id, lane.Id);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
            work.Store.CostRecords.Add(Seed.Cost(session, 1));
        });

        var act = () => _harness.CommitAsync(work => work.Store.AgentSessions.Remove(session));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreInvalidReference);
    }
}
