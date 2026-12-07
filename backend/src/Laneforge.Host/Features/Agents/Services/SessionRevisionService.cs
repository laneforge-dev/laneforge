using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed partial class SessionRevisionService(
    ILaneforgeDatabase database,
    AgentEventPublisher publisher,
    ILogger<SessionRevisionService> logger)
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
            if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is not { } stored)
            {
                return null;
            }

            publisher.PublishSession(stored, isLive());
            return stored;
        }, cancellationToken);

    public async Task<AgentSession?> TryBumpAndPublishAsync(Guid sessionId, Func<bool> isLive)
    {
        try
        {
            return await BumpAndPublishAsync(sessionId, isLive, CancellationToken.None);
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException)
        {
            LogPublishFailed(sessionId, exception);
            return null;
        }
    }

    public async Task<IReadOnlyList<Guid>> FindIdsAsync(Func<AgentSession, bool> match, CancellationToken cancellationToken) =>
        [.. (await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken)).Where(match).Select(session => session.Id)];

    public async Task TryBumpByExternalIdAsync(AgentVendor vendor, string externalSessionId)
    {
        try
        {
            if (await database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, CancellationToken.None) is { } session)
            {
                await BumpAndPublishAsync(session.Id, () => false, CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException)
        {
            LogPublishFailed(externalSessionId, exception);
        }
    }

    public async Task TryBumpAllAsync(IEnumerable<Guid> sessionIds)
    {
        foreach (var sessionId in sessionIds)
        {
            await TryBumpAndPublishAsync(sessionId, () => false);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing the revision of agent session {SessionId} failed")]
    private partial void LogPublishFailed(Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing the revision of observed session {ExternalSessionId} failed")]
    private partial void LogPublishFailed(string externalSessionId, Exception exception);
}
