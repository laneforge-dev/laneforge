using Laneforge.Agents.Models.Hooks;
using Laneforge.App.IntegrationTests.Support;
using Laneforge.Agents.Models.Identity;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Hosting;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal static class SessionHarnessExtensions
{
    public static async Task<T> SendAsync<T>(this AppHarness harness, ICommand<T> command)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(command, TestContext.Current.CancellationToken);
    }

    public static async Task<T> QueryAsync<T>(this AppHarness harness, IQuery<T> query)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IMediator>().Send(query, TestContext.Current.CancellationToken);
    }

    public static async Task<T> LoadAsync<T>(this AppHarness harness, Func<ILaneforgeStore, CancellationToken, Task<T>> read)
    {
        await using var scope = harness.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<ILaneforgeStore>(), TestContext.Current.CancellationToken);
    }

    public static Task<AgentSessionRecord> SessionAsync(this AppHarness harness, Guid sessionId) =>
        harness.LoadAsync((store, token) => store.AgentSessions.FirstOrDefaultAsync(session => session.Id == sessionId, token)!)!;

    public static Task<IReadOnlyList<AgentEventRecord>> EventsAsync(this AppHarness harness, Guid sessionId) =>
        harness.LoadAsync((store, token) => store.AgentEvents.Where(row => row.SessionId == sessionId).OrderBy(row => row.Sequence).ToListAsync(token));

    public static async Task<HookReply> HookAsync(this AppHarness harness, FakeAgent agent, AgentHookKind kind, AgentHookRequest request)
    {
        agent.Hooks.OnParse(kind, request);
        return await harness.Live.HookAsync(agent.Descriptor.Id, kind, "{}"u8.ToArray(), TestContext.Current.CancellationToken);
    }

    public static async Task<AgentSessionRecord> AddObservedAsync(this SessionWorld world, string externalSessionId, AgentSessionStatusContract status = AgentSessionStatusContract.Stopped)
    {
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        session.Kind = AgentSessionKindContract.Observed;
        session.AgentId = world.Agent.Descriptor.Id;
        session.ExternalSessionId = externalSessionId;
        session.Cwd = world.Lane.WorktreePath!;
        session.Status = status;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        return session;
    }

    public static async Task<T> AdvanceUntilDoneAsync<T>(this AppHarness harness, Task<T> pending, TimeSpan step)
    {
        await Laneforge.Testing.Async.Eventually.UntilAsync(() =>
        {
            if (!pending.IsCompleted)
            {
                harness.Time.Advance(step);
            }

            return pending.IsCompleted;
        }, cancellationToken: TestContext.Current.CancellationToken);
        return await pending;
    }

    public static AgentId Id(this FakeAgent agent) => agent.Descriptor.Id;
}
