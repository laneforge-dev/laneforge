using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    private static readonly AgentSessionStatus[] RunningStatuses = [AgentSessionStatus.Starting, AgentSessionStatus.Running];

    public Task<AgentSessionContract> ArchiveAsync(Guid sessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, async () =>
        {
            var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            if (session.ArchivedAt is not null)
            {
                return session.ToContract(IsLive(sessionId), liveSessions);
            }

            if (session.Kind == AgentSessionKind.Managed && (IsLive(sessionId) || RunningStatuses.Contains(session.Status)))
            {
                throw new AgentArchiveActiveException(sessionId);
            }

            return await SetArchivedAtAsync(sessionId, timeProvider.GetUtcNow(), cancellationToken);
        }, cancellationToken);

    public Task<AgentSessionContract> UnarchiveAsync(Guid sessionId, CancellationToken cancellationToken) =>
        WithLifecycleLockAsync(sessionId, async () =>
        {
            var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            return session.ArchivedAt is null
                ? session.ToContract(IsLive(sessionId), liveSessions)
                : await SetArchivedAtAsync(sessionId, null, cancellationToken);
        }, cancellationToken);

    private async Task<AgentSessionContract> SetArchivedAtAsync(
        Guid sessionId,
        DateTimeOffset? archivedAt,
        CancellationToken cancellationToken)
    {
        return await revisions.Locks.RunAsync(sessionId, async () =>
        {
            database.AgentSessions.SetArchivedAt(sessionId, archivedAt);
            await database.SaveChangesAsync(cancellationToken);
            var stored = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            PublishSession(stored);
            return stored.ToContract(IsLive(sessionId), liveSessions);
        }, cancellationToken);
    }
}
