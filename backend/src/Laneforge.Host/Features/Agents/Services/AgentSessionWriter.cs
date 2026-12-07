using Laneforge.Core.Store.Exceptions;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed partial class AgentSessionWriter(
    ILaneforgeDatabase database,
    AgentEventPublisher publisher,
    ILogger<AgentSessionWriter> logger)
{
    private readonly SessionLockPool _locks = new();

    public Task<AgentSession> AddAsync(
        AgentSession session,
        CancellationToken cancellationToken,
        Action? alsoWrite = null,
        Action? afterSave = null) =>
        _locks.RunAsync(session.Id, async () =>
        {
            var added = session with { Revision = 0 };
            database.AgentSessions.Add(added);
            alsoWrite?.Invoke();
            await database.SaveChangesAsync(cancellationToken);
            afterSave?.Invoke();
            publisher.PublishSession(added, false);
            return added;
        }, cancellationToken);

    public Task<AgentSession?> UpdateAsync(
        Guid sessionId,
        Func<AgentSession, AgentSession> change,
        CancellationToken cancellationToken,
        Func<bool>? isLive = null,
        Action? alsoWrite = null,
        Action? afterSave = null) =>
        UpdateAsync(sessionId, session => Task.FromResult(change(session)), cancellationToken, isLive, alsoWrite, afterSave);

    public Task<AgentSession?> UpdateAsync(
        Guid sessionId,
        Func<AgentSession, Task<AgentSession>> change,
        CancellationToken cancellationToken,
        Func<bool>? isLive = null,
        Action? alsoWrite = null,
        Action? afterSave = null) =>
        _locks.RunAsync<AgentSession?>(sessionId, async () =>
        {
            if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is not { } stored)
            {
                alsoWrite?.Invoke();
                await database.SaveChangesAsync(cancellationToken);
                afterSave?.Invoke();
                return null;
            }

            var changed = await change(stored) with { Revision = stored.Revision };
            alsoWrite?.Invoke();
            if (changed == stored)
            {
                await database.SaveChangesAsync(cancellationToken);
                afterSave?.Invoke();
                return stored;
            }

            changed = changed with { Revision = stored.Revision + 1 };
            database.AgentSessions.Update(changed);
            await database.SaveChangesAsync(cancellationToken);
            afterSave?.Invoke();
            if (changed with { UpdatedAt = stored.UpdatedAt } != stored with { Revision = changed.Revision })
            {
                publisher.PublishSession(changed, isLive?.Invoke() ?? false);
            }

            return changed;
        }, cancellationToken);

    public Task<AgentSession?> TouchAsync(Guid sessionId, CancellationToken cancellationToken, Func<bool>? isLive = null) =>
        _locks.RunAsync<AgentSession?>(sessionId, async () =>
        {
            if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is not { } stored)
            {
                return null;
            }

            var touched = stored with { Revision = stored.Revision + 1 };
            database.AgentSessions.Update(touched);
            await database.SaveChangesAsync(cancellationToken);
            publisher.PublishSession(touched, isLive?.Invoke() ?? false);
            return touched;
        }, cancellationToken);

    public Task RemoveAsync(Guid sessionId, CancellationToken cancellationToken) =>
        _locks.RunAsync(sessionId, async () =>
        {
            if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is { } stored)
            {
                database.AgentSessions.Remove(stored);
                await database.SaveChangesAsync(cancellationToken);
            }
        }, cancellationToken);

    public async Task<AgentSession?> TryTouchAsync(Guid sessionId, Func<bool>? isLive = null)
    {
        try
        {
            return await TouchAsync(sessionId, CancellationToken.None, isLive);
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException)
        {
            LogPublishFailed(sessionId, exception);
            return null;
        }
    }

    public async Task TryTouchByExternalIdAsync(AgentVendor vendor, string externalSessionId)
    {
        try
        {
            if (await database.AgentSessions.FindByExternalIdAsync(vendor, externalSessionId, CancellationToken.None) is { } session)
            {
                await TouchAsync(session.Id, CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException)
        {
            LogPublishFailed(externalSessionId, exception);
        }
    }

    public async Task TryTouchAllAsync(IEnumerable<Guid> sessionIds)
    {
        foreach (var sessionId in sessionIds)
        {
            await TryTouchAsync(sessionId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing the revision of agent session {SessionId} failed")]
    private partial void LogPublishFailed(Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing the revision of observed session {ExternalSessionId} failed")]
    private partial void LogPublishFailed(string externalSessionId, Exception exception);
}
