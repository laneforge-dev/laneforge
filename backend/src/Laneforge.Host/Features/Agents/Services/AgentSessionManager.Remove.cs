using Laneforge.Core.PendingInputs;
using Laneforge.Core.PendingInputs.Models;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    /// <summary>Stops a managed session if it is running and deletes it with its events.</summary>
    public async Task DeleteManagedAsync(Guid sessionId, CancellationToken cancellationToken) =>
        await WithLifecycleLockAsync(sessionId, async () =>
        {
            var session = await database.AgentSessions.FindAsync(sessionId, cancellationToken);
            if (session is not { Kind: AgentSessionKind.Managed })
            {
                return false;
            }

            if (_runs.TryGetValue(sessionId, out var live))
            {
                await live.Run.StopAsync(cancellationToken);
                await live.Pump;
            }

            pendingInputs.ResolveAll(sessionId, PendingInputStatus.Cancelled, IsBlocking);
            database.AgentSessions.Remove(session);
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }, cancellationToken);

    /// <summary>Deletes every managed session that belongs to a lane or, when <paramref name="laneId"/> is null, to a repository.</summary>
    public async Task DeleteManagedSessionsAsync(Guid repositoryId, Guid? laneId, CancellationToken cancellationToken)
    {
        var sessions = await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken);
        foreach (var session in sessions.Where(session =>
                     session.Kind == AgentSessionKind.Managed
                     && (laneId is null ? session.RepositoryId == repositoryId : session.LaneId == laneId)))
        {
            await DeleteManagedAsync(session.Id, cancellationToken);
        }
    }
}
