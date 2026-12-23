using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.IntegrationTests.Sessions.Support;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Sessions.Cleanup;
using Laneforge.App.Sessions.Recovery;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions;

public sealed class CleanupRecoveryTests
{
    private static readonly DateTimeOffset LastActivity = Seed.Now.AddMinutes(-25);

    [Fact]
    public async Task Soft_delete_keeps_the_row_and_removes_its_events()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var session = await world.AddObservedAsync("ext-1");
        await world.Harness.CommitAsync(work =>
        {
            work.Store.AgentEvents.Add(Seed.Event(session.Id));
            work.Store.CostRecords.Add(Seed.Cost(session, 1));
        });

        await using (var scope = world.Harness.Services.CreateAsyncScope())
        {
            await using var work = scope.ServiceProvider.GetRequiredService<IUnitOfWorkFactory>().Begin();
            var current = await world.Harness.SessionAsync(session.Id);
            await scope.ServiceProvider.GetRequiredService<SessionCleanup>().MarkDeletedAsync(work, current, Seed.Now, TestContext.Current.CancellationToken);
            await work.CommitAsync(TestContext.Current.CancellationToken);
        }

        (await world.Harness.SessionAsync(session.Id)).DeletedAt.Should().NotBeNull();
        (await world.Harness.EventsAsync(session.Id)).Should().BeEmpty();
        (await world.Harness.ReadAsync(store => store.CostRecords.Count())).Should().Be(1);
        world.Harness.ClientEvents.Should().HavePublished<AgentSessionDeleted>(deleted => deleted.SessionId == session.Id && deleted.LaneId == world.Lane.Id);
    }

    [Fact]
    public async Task Recovery_marks_interrupted_managed_sessions()
    {
        await using var world = await SessionWorld.CreateAsync(FakeAgent.Exclusive());
        var resumable = Managed(world, "ext-1", AgentSessionStatusContract.Idle);
        var interrupted = Managed(world, "ext-3", AgentSessionStatusContract.Running);
        var stopped = Managed(world, null, AgentSessionStatusContract.Idle);
        var observed = await world.AddObservedAsync("ext-2", AgentSessionStatusContract.Running);
        await world.Harness.CommitAsync(work =>
        {
            work.Store.AgentSessions.Add(resumable);
            work.Store.AgentSessions.Add(interrupted);
            work.Store.AgentSessions.Add(stopped);
        });

        await using (var scope = world.Harness.Services.CreateAsyncScope())
        {
            var recovery = scope.ServiceProvider.GetServices<IStartupRecovery>().OfType<SessionRecovery>().Single();
            recovery.Stage.Should().Be(App.Startup.StartupRecoveryStage.Sessions);
            await recovery.RecoverAsync(TestContext.Current.CancellationToken);
        }

        (await world.Harness.SessionAsync(resumable.Id)).Status.Should().Be(AgentSessionStatusContract.Resumable);
        (await world.Harness.SessionAsync(interrupted.Id)).Status.Should().Be(AgentSessionStatusContract.Stopped);
        (await world.Harness.SessionAsync(stopped.Id)).Status.Should().Be(AgentSessionStatusContract.Stopped);
        (await world.Harness.SessionAsync(observed.Id)).Status.Should().Be(AgentSessionStatusContract.Running);
        (await world.Harness.SessionAsync(resumable.Id)).UpdatedAt.Should().Be(LastActivity);
        (await world.Harness.SessionAsync(interrupted.Id)).UpdatedAt.Should().Be(LastActivity);
        (await world.Harness.SessionAsync(stopped.Id)).UpdatedAt.Should().Be(LastActivity);
    }

    private static App.Sessions.Models.AgentSessionRecord Managed(SessionWorld world, string? externalSessionId, AgentSessionStatusContract status)
    {
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        session.AgentId = world.Agent.Descriptor.Id;
        session.ExternalSessionId = externalSessionId;
        session.Status = status;
        session.UpdatedAt = LastActivity;
        return session;
    }
}
