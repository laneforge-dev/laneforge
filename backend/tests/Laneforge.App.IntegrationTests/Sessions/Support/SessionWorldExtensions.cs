using Laneforge.App.IntegrationTests.Support;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Start;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Testing.Async;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal static class SessionWorldExtensions
{
    public static Task<AgentSessionContract> StartAsync(this SessionWorld world, string prompt) =>
        world.Harness.SendAsync(new StartSessionCommand(world.Agent.Id().Value, world.Lane.Id, prompt, null, null, null, []));

    public static async Task<AgentSessionRecord> AddManagedAsync(this SessionWorld world, string? externalSessionId, AgentSessionStatusContract status)
    {
        var session = Seed.Session(world.Repository.Id, world.Lane.Id);
        session.AgentId = world.Agent.Id();
        session.ExternalSessionId = externalSessionId;
        session.Cwd = world.Lane.WorktreePath!;
        session.Status = status;
        await world.Harness.CommitAsync(work => work.Store.AgentSessions.Add(session));
        return session;
    }

    public static async Task<AgentSessionRecord> OnlySessionAsync(this SessionWorld world) =>
        (await world.Harness.LoadAsync((store, token) => store.AgentSessions.Where(session => session.LaneId == world.Lane.Id).ToListAsync(token))).Should().ContainSingle().Which;

    public static Task UntilAsync(this SessionWorld world, Func<Task<bool>> condition) =>
        Eventually.UntilAsync(_ => condition(), cancellationToken: TestContext.Current.CancellationToken);

    public static Task UntilStatusAsync(this SessionWorld world, Guid sessionId, AgentSessionStatusContract status) =>
        world.UntilAsync(async () => (await world.Harness.SessionAsync(sessionId)).Status == status);

    public static Task UntilUnreadAsync(this SessionWorld world, Guid sessionId, bool unread) =>
        world.UntilAsync(async () =>
        {
            var session = await world.Harness.SessionAsync(sessionId);
            return session.LastResponseSequence is not null && session.LastResponseSequence != session.ReviewedSequence == unread;
        });
}
