using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Persistence;

public sealed class UnitOfWorkTests : IAsyncLifetime
{
    private readonly TestHandledEventLog _handled = new();
    private AppHarness _harness = null!;

    public async ValueTask InitializeAsync()
    {
        _harness = AppHarness.Create()
            .WithServices(services => services
                .AddSingleton(_handled)
                .AddScoped<IEventHandler<TestHandledEvent>, TestHandledEventHandler>())
            .Build();
        await _harness.InitializeAsync();
    }

    public async ValueTask DisposeAsync() => await _harness.DisposeAsync();

    [Fact]
    public async Task Commit_applies_changes_in_order_in_one_transaction()
    {
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);

        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            lane.Name = "renamed";
            work.Store.Lanes.Update(lane);
        });

        (await _harness.ReadAsync(store => store.Lanes.Single().Name)).Should().Be("renamed");
    }

    [Fact]
    public async Task Failed_commit_applies_nothing()
    {
        var repository = Seed.Repository();

        var act = () => _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(Seed.Lane(Guid.NewGuid()));
        });

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreInvalidReference);
        (await _harness.ReadAsync(store => store.Repositories.Count())).Should().Be(0);
    }

    [Fact]
    public async Task Dispose_without_commit_discards_changes()
    {
        await using (var scope = _harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            work.Store.Repositories.Add(Seed.Repository());
        }

        (await _harness.ReadAsync(store => store.Repositories.Count())).Should().Be(0);
    }

    [Fact]
    public async Task Unique_violation_maps_to_conflict()
    {
        await _harness.CommitAsync(work => work.Store.Repositories.Add(Seed.Repository("/same")));

        var act = () => _harness.CommitAsync(work => work.Store.Repositories.Add(Seed.Repository("/same")));

        var exception = (await act.Should().ThrowAsync<LaneforgeException>()).Which;
        exception.Kind.Should().Be(LaneforgeErrorKind.Conflict);
        exception.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
    }

    [Fact]
    public async Task Foreign_key_violation_maps_to_invalid()
    {
        var act = () => _harness.CommitAsync(work => work.Store.Lanes.Add(Seed.Lane(Guid.NewGuid())));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.Kind.Should().Be(LaneforgeErrorKind.Invalid);
    }

    [Fact]
    public async Task Events_are_published_and_dispatched_only_after_commit()
    {
        var ready = new ReadyEvent(Seed.Now, Resumed: true);
        await using var scope = _harness.Services.CreateAsyncScope();
        await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
        work.Store.Repositories.Add(Seed.Repository());
        work.Events.Add(new TestHandledEvent(1));
        work.Events.Publish(ready);

        _handled.Handled.Should().BeEmpty();
        _harness.ClientEvents.Should().NotHavePublished<ReadyEvent>();

        await work.CommitAsync(TestContext.Current.CancellationToken);

        _handled.Handled.Should().Equal(1);
        _harness.ClientEvents.Should().HavePublished<ReadyEvent>(published => published == ready);
    }

    [Fact]
    public async Task Nothing_is_published_when_commit_fails()
    {
        var act = () => _harness.CommitAsync(work =>
        {
            work.Store.Lanes.Add(Seed.Lane(Guid.NewGuid()));
            work.Events.Add(new TestHandledEvent(2));
            work.Events.Publish(new ReadyEvent(Seed.Now, Resumed: false));
        });

        await act.Should().ThrowAsync<LaneforgeException>();
        _handled.Handled.Should().BeEmpty();
        _harness.ClientEvents.Should().NotHavePublished<ReadyEvent>();
    }

    [Fact]
    public async Task Read_only_store_throws_on_add()
    {
        await using var scope = _harness.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ILaneforgeStore>();

        var act = () => store.Repositories.Add(Seed.Repository());

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public async Task Agent_events_keep_the_sequence_the_caller_gives()
    {
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);
        var first = Seed.Session(repository.Id, lane.Id);
        var second = Seed.Session(repository.Id, lane.Id);
        var events = new List<AgentEventRecord>
        {
            Sequenced(first.Id, 5), Sequenced(first.Id, 6), Sequenced(second.Id, 1), Sequenced(first.Id, 9)
        };

        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(first);
            work.Store.AgentSessions.Add(second);
            foreach (var agentEvent in events)
            {
                work.Store.AgentEvents.Add(agentEvent);
            }
        });

        events.Should().OnlyContain(agentEvent => agentEvent.Id > 0);
        (await _harness.ReadAsync(store => store.AgentEvents.Where(e => e.SessionId == first.Id).Select(e => e.Sequence).ToList()))
            .Should().BeEquivalentTo([5L, 6L, 9L]);
    }

    [Fact]
    public async Task An_existing_event_sequence_fails_the_whole_batch_with_a_conflict()
    {
        var repository = Seed.Repository();
        var lane = Seed.Lane(repository.Id);
        var session = Seed.Session(repository.Id, lane.Id);
        await _harness.CommitAsync(work =>
        {
            work.Store.Repositories.Add(repository);
            work.Store.Lanes.Add(lane);
            work.Store.AgentSessions.Add(session);
            work.Store.AgentEvents.Add(Sequenced(session.Id, 1));
        });

        var act = () => _harness.CommitAsync(work =>
        {
            work.Store.AgentEvents.Add(Sequenced(session.Id, 2));
            work.Store.AgentEvents.Add(Sequenced(session.Id, 1));
        });

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.Kind.Should().Be(LaneforgeErrorKind.Conflict);
        (await _harness.ReadAsync(store => store.AgentEvents.Where(e => e.SessionId == session.Id).Select(e => e.Sequence).ToList()))
            .Should().Equal(1L);
    }

    private static AgentEventRecord Sequenced(Guid sessionId, long sequence)
    {
        var agentEvent = Seed.Event(sessionId);
        agentEvent.Sequence = sequence;
        return agentEvent;
    }
}
