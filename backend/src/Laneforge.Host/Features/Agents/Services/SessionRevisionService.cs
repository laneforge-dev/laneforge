using Laneforge.Host.Features.Agents.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class SessionRevisionService(ILaneforgeDatabase database, AgentEventPublisher publisher)
{
    public SessionLockPool Locks { get; } = new();

    public Task<AgentSession?> BumpAndPublishAsync(Guid sessionId, Func<bool> isLive, CancellationToken cancellationToken) =>
        Locks.RunAsync<AgentSession?>(sessionId, async () =>
        {
            if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is null)
            {
                return null;
            }

            database.AgentSessions.IncrementRevision(sessionId);
            await database.SaveChangesAsync(cancellationToken);
            var stored = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            publisher.PublishSession(stored, isLive());
            return stored;
        }, cancellationToken);
}
