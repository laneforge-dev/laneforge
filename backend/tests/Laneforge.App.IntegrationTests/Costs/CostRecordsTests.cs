using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Async;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Costs;

public sealed class CostRecordsTests
{
    [Fact]
    public async Task Applier_writes_one_record_per_usage_with_the_events()
    {
        var agent = FakeAgent.Exclusive();
        agent.Sessions.NextSession(new FakeAgentScript().Then(
            AgentEvents.Usage("claude-sonnet-4-6", 1000, 100, 0.1),
            AgentEvents.Usage("claude-sonnet-4-6", 2000, 200, 0.2),
            AgentEvents.Usage("my-local-model", 3000, 300, 0.3),
            AgentEvents.Status(AgentStatus.Idle)));
        await using var world = await SessionWorld.CreateAsync(agent);

        var started = await world.Harness.SendAsync(new StartSessionCommand(agent.Descriptor.Id.Value, world.Lane.Id, "go", null, null, null, []));
        await Eventually.UntilAsync(async _ => (await world.Harness.SessionAsync(started.Id)).Status == AgentSessionStatusContract.Idle, cancellationToken: TestContext.Current.CancellationToken);

        var events = await world.Harness.EventsAsync(started.Id);
        var records = await world.Harness.LoadAsync((store, token) => store.CostRecords.Where(record => record.SessionId == started.Id).OrderBy(record => record.EventSequence).ToListAsync(token));
        records.Select(record => record.EventSequence).Should().Equal(events.Where(row => row.Kind == "usage").Select(row => row.Sequence));
        records.Select(record => record.CostUsd).Should().Equal(0.1, 0.2, 0.3);
        records.Should().OnlyContain(record => record.LaneId == world.Lane.Id && record.RepositoryId == world.Repository.Id && record.Source == CostSourceContract.Reported);
    }

    [Fact]
    public async Task Rollback_writes_no_records()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));

        await using (var scope = world.Harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            work.Store.CostRecords.Add(Seed.Cost(session, 1));
        }

        (await world.Harness.LoadAsync((store, token) => store.CostRecords.ToListAsync(token))).Should().BeEmpty();
    }

    [Fact]
    public async Task Replaying_the_same_sequence_is_rejected()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        await world.Harness.CommitAsync(work =>
        {
            work.Store.AgentSessions.Add(session);
            work.Store.CostRecords.Add(Seed.Cost(session, 1));
        });

        var act = () => world.Harness.CommitAsync(work => work.Store.CostRecords.Add(Seed.Cost(session, 1)));

        (await act.Should().ThrowAsync<LaneforgeException>()).Which.ErrorCode.Should().Be(ErrorCodes.StoreConflict);
    }
}
