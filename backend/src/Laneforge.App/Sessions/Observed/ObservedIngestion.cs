using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Live.Messages;
using Laneforge.App.Metrics;
using Laneforge.App.Persistence;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Events;
using Laneforge.App.Sessions.Exceptions;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Sessions.Start;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Observed;

[ScopedService]
internal sealed partial class ObservedIngestion(
    IAgentFactory agents,
    ILaneforgeStore store,
    IUnitOfWorkFactory unitOfWork,
    AgentEventApplier applier,
    AgentEffectRunner effects,
    ObservedLaneResolver lanes,
    IRuntimeLocks locks,
    LiveSessions liveSessions,
    SessionViews views,
    ISettings<GeneralSettings> general,
    ISettings<AgentsSettings> agentSettings,
    IOptions<ObservedOptions> options,
    TimeProvider time,
    ILogger<ObservedIngestion> logger) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var discover = general.Current.DiscoverSessions;
        foreach (var agent in agents.All)
        {
            var settings = agentSettings.Current.For(agent.Descriptor.Id);
            IReadOnlyList<ObservedSource> changed;
            try
            {
                changed = await agent.ObservedSessions.FindChangedAsync(new ObservedScan(now - options.Value.MaxAge, settings), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogScanFailed(agent.Descriptor.Id.Value, exception);
                continue;
            }

            List<ObservedSource>? unknown = null;
            foreach (var source in changed)
            {
                var cursor = await store.ObservedCursors.FindAsync(source.Key, cancellationToken);
                if (cursor is null)
                {
                    (unknown ??= []).Add(source);
                    continue;
                }

                if (cursor.LastWriteTime == source.ChangedAt)
                {
                    continue;
                }

                await TryIngestAsync(agent, source, cursor.SessionId, now, cancellationToken);
            }

            if (discover && unknown is not null)
            {
                await DiscoverAsync(agent, unknown, now, cancellationToken);
            }
        }

        await SettleQuietSessionsAsync(now, cancellationToken);
    }

    public async Task<AgentSessionRecord?> FindForHookAsync(IAgent agent, string? externalSessionId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(externalSessionId))
        {
            return null;
        }

        var session = await store.AgentSessions.FindByExternalIdAsync(agent.Descriptor.Id, externalSessionId, cancellationToken);
        if (session is not null)
        {
            if (session.DeletedAt is null)
            {
                return session;
            }

            if (await store.IsBlockedAsync(session, cancellationToken))
            {
                return null;
            }
        }

        if (!general.Current.DiscoverSessions)
        {
            return null;
        }

        var settings = agentSettings.Current.For(agent.Descriptor.Id);
        if (await agent.ObservedSessions.FindAsync(externalSessionId, settings, cancellationToken) is not { } source)
        {
            return null;
        }

        var details = await agent.ObservedSessions.ReadDetailsAsync(source, settings, cancellationToken);
        var outcome = await ImportAsync(agent.Descriptor.Id, details.Head, cancellationToken);
        return outcome.SessionId is { } sessionId ? await store.AgentSessions.FindActiveAsync(sessionId, cancellationToken) : null;
    }

    public async Task<SessionImportOutcome> ImportAsync(AgentId agentId, ObservedSessionHead head, CancellationToken cancellationToken)
    {
        using var importLease = await locks.AcquireAsync(new SessionImportLock(new SessionImportKey(agentId, head.ExternalSessionId)), cancellationToken);
        var existing = await store.AgentSessions.FindByExternalIdAsync(agentId, head.ExternalSessionId, cancellationToken);
        if (existing is not null && await store.IsBlockedAsync(existing, cancellationToken))
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.Deleted);
        }

        if (existing is { DeletedAt: null })
        {
            return SessionImportOutcome.Imported(existing.Id);
        }

        var now = time.GetUtcNow();
        if (head.LastActivityAt < now - options.Value.ImportMaxAge)
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.TooOld);
        }

        var match = await lanes.MatchAsync(head.Cwd, cancellationToken);
        if (match is not { LaneId: { } laneId, RepositoryId: { } repositoryId })
        {
            return SessionImportOutcome.Skip(SessionImportSkipReason.NotRegistered);
        }

        var session = new AgentSessionRecord
        {
            Id = Guid.NewGuid(),
            Kind = AgentSessionKindContract.Observed,
            AgentId = agentId,
            RepositoryId = repositoryId,
            LaneId = laneId,
            ExternalSessionId = head.ExternalSessionId,
            Cwd = head.Cwd ?? "",
            Status = AgentSessionStatusContract.Stopped,
            Title = head.Title ?? (head.FirstPrompt is { } prompt ? AgentSessionTitle.FromPrompt(prompt) : null),
            CreatedAt = now,
            UpdatedAt = head.LastActivityAt
        };
        await using (var work = unitOfWork.Begin())
        {
            if (existing is null)
            {
                work.Store.AgentSessions.Add(session);
            }
            else
            {
                await work.Store.CarryOverAsync(existing, session, cancellationToken);
                work.Store.AgentSessions.Update(session);
            }

            work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
            await work.CommitAsync(cancellationToken);
        }

        var agent = agents.Get(agentId);
        await IngestAsync(agent, head.Source, session.Id, now, true, cancellationToken);
        return SessionImportOutcome.Imported(session.Id);
    }

    public async Task CatchUpAsync(AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (session.ExternalSessionId is not { } externalId)
        {
            return;
        }

        var agent = agents.Get(session.AgentId);
        var settings = agentSettings.Current.For(session.AgentId);
        if (await agent.ObservedSessions.FindAsync(externalId, settings, cancellationToken) is { } source)
        {
            await IngestAsync(agent, source, session.Id, time.GetUtcNow(), false, cancellationToken);
        }
    }

    public async Task<AgentSessionRecord> TakeOverAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(sessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        if (session.Kind != AgentSessionKindContract.Observed)
        {
            throw new SessionAlreadyManagedException(sessionId);
        }

        foreach (var cursor in await work.Store.ObservedCursors.ForSessionAsync(sessionId, cancellationToken))
        {
            work.Store.ObservedCursors.Remove(cursor);
        }

        session.Kind = AgentSessionKindContract.Managed;
        session.Status = AgentSessionStatusContract.Resumable;
        session.Mode = general.Current.DefaultMode;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        await work.CommitAsync(cancellationToken);
        return session;
    }

    public async Task ReturnToTerminalAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        await CatchUpAsync(session, cancellationToken);
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(sessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        session = await work.Store.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        session.Kind = AgentSessionKindContract.Observed;
        session.Status = AgentSessionStatusContract.Stopped;
        session.Revision++;
        work.Store.AgentSessions.Update(session);
        work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        await work.CommitAsync(cancellationToken);
    }

    private async Task DiscoverAsync(IAgent agent, IReadOnlyList<ObservedSource> unknown, DateTimeOffset now, CancellationToken cancellationToken)
    {
        IReadOnlyList<ObservedSessionHead> heads;
        try
        {
            heads = await agent.ObservedSessions.ListAsync(now - options.Value.MaxAge, agentSettings.Current.For(agent.Descriptor.Id), cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogScanFailed(agent.Descriptor.Id.Value, exception);
            return;
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in unknown)
        {
            keys.Add(source.Key);
        }

        foreach (var head in heads)
        {
            if (!keys.Contains(head.Source.Key))
            {
                continue;
            }

            try
            {
                var existing = await store.AgentSessions.FindByExternalIdAsync(agent.Descriptor.Id, head.ExternalSessionId, cancellationToken);
                if (existing is { DeletedAt: null } || (existing is not null && await store.IsBlockedAsync(existing, cancellationToken)))
                {
                    if (existing is { DeletedAt: null, Kind: AgentSessionKindContract.Observed })
                    {
                        await IngestAsync(agent, head.Source, existing.Id, now, false, cancellationToken);
                    }

                    continue;
                }

                var match = await lanes.MatchAsync(head.Cwd, cancellationToken);
                if (match.LaneId is { } laneId && !liveSessions.HasPendingStart(laneId))
                {
                    await ImportAsync(agent.Descriptor.Id, head, cancellationToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogIngestFailed(head.Source.Key, exception);
            }
        }
    }

    private async Task TryIngestAsync(IAgent agent, ObservedSource source, Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            await IngestAsync(agent, source, sessionId, now, false, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogIngestFailed(source.Key, exception);
        }
    }

    private async Task IngestAsync(IAgent agent, ObservedSource source, Guid sessionId, DateTimeOffset now, bool importing, CancellationToken cancellationToken)
    {
        var settings = agentSettings.Current.For(agent.Descriptor.Id);
        while (await IngestNextAsync(agent, source, sessionId, settings, now, importing, cancellationToken))
        {
        }
    }

    private async Task<bool> IngestNextAsync(IAgent agent, ObservedSource source, Guid sessionId, AgentSettings settings, DateTimeOffset now, bool importing, CancellationToken cancellationToken)
    {
        ObservedChunk chunk;
        AppliedEffects? applied;
        using (await locks.AcquireAsync(new ObservedSourceLock(source.Key), cancellationToken))
        {
            var cursor = await store.ObservedCursors.FindAsync(source.Key, cancellationToken);
            var position = cursor is null ? (ObservedCursor?)null : new ObservedCursor(cursor.Cursor);
            chunk = await agent.ObservedSessions.ReadAsync(source, position, settings, cancellationToken);
            AppMetrics.ObservedChunks.Add(1);
            if (chunk.Events.Count == 0 && cursor is not null && cursor.Cursor == chunk.Next.Value && cursor.LastWriteTime == source.ChangedAt)
            {
                return false;
            }

            applied = await ApplyChunkAsync(source, sessionId, chunk, now, importing, cancellationToken);
        }

        if (applied is not null)
        {
            await effects.RunAsync(null, applied, cancellationToken);
        }

        return chunk.HasMore;
    }

    private async Task<AppliedEffects?> ApplyChunkAsync(ObservedSource source, Guid sessionId, ObservedChunk chunk, DateTimeOffset now, bool importing, CancellationToken cancellationToken)
    {
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(sessionId), cancellationToken);
        await using var work = unitOfWork.Begin();
        var session = await work.Store.AgentSessions.FindActiveAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return null;
        }

        var cursor = await work.Store.ObservedCursors.FindAsync(source.Key, cancellationToken);
        AppliedEffects? applied = null;
        if (session.Kind == AgentSessionKindContract.Observed && !(chunk.Restarted && cursor is not null))
        {
            var from = await work.Store.NextEventSequenceAsync(session.Id, cancellationToken);
            if (chunk.Events.Count > 0)
            {
                applied = await applier.ApplyAsync(work, session, chunk.Events, null, publishEach: false, cancellationToken);
                work.Events.Publish(new AgentEventsAppended(session.Id, session.LaneId, from, from + chunk.Events.Count - 1));
            }

            UpdateFromChunk(session, chunk, source, now, importing);
            session.Revision++;
            work.Store.AgentSessions.Update(session);
            work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
        }
        else if (chunk.Restarted && cursor is not null)
        {
            LogRestarted(source.Key, session.Id);
        }

        work.Store.ObservedCursors.Set(cursor, source.Key, session.Id, chunk.Next.Value, source.ChangedAt, now);
        await work.CommitAsync(cancellationToken);
        return applied;
    }

    private void UpdateFromChunk(AgentSessionRecord session, ObservedChunk chunk, ObservedSource source, DateTimeOffset now, bool importing)
    {
        session.Cwd = chunk.Cwd ?? session.Cwd;
        session.Title = chunk.Title ?? session.Title ?? FirstPrompt(chunk.Events);
        session.TotalCostUsd = chunk.TotalCostUsd ?? session.TotalCostUsd;
        if (chunk.TotalCostUsd is not null)
        {
            session.CostEstimated = false;
        }

        session.Status = StatusAt(chunk.Turn != ObservedTurn.Open, source.ChangedAt, now);
        session.UpdatedAt = source.ChangedAt;
        if (chunk.Turn == ObservedTurn.Completed)
        {
            SessionStateReducer.EndTurn(session);
            if (importing && (chunk.HasMore || session.Status == AgentSessionStatusContract.Stopped))
            {
                session.ReviewedSequence = session.LastResponseSequence;
            }
        }
    }

    private async Task SettleQuietSessionsAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var active = await store.AgentSessions.Active()
            .Where(session => session.Kind == AgentSessionKindContract.Observed
                              && (session.Status == AgentSessionStatusContract.Running || session.Status == AgentSessionStatusContract.Idle))
            .ToListAsync(cancellationToken);
        foreach (var candidate in active)
        {
            var settled = StatusAt(candidate.Status == AgentSessionStatusContract.Idle, candidate.UpdatedAt, now);
            if (settled == candidate.Status)
            {
                continue;
            }

            using var writeLease = await locks.AcquireAsync(new SessionWriteLock(candidate.Id), cancellationToken);
            await using var work = unitOfWork.Begin();
            var session = await work.Store.AgentSessions.FindActiveAsync(candidate.Id, cancellationToken);
            if (session is not { Kind: AgentSessionKindContract.Observed } || session.Status != candidate.Status)
            {
                continue;
            }

            session.Status = settled;
            session.Revision++;
            work.Store.AgentSessions.Update(session);
            work.Events.Publish(new AgentSessionChanged(session.Id, await views.ToContractAsync(session, cancellationToken)));
            await work.CommitAsync(cancellationToken);
        }
    }

    private AgentSessionStatusContract StatusAt(bool turnEnded, DateTimeOffset lastActivity, DateTimeOffset now)
    {
        var quiet = now - lastActivity;
        if (turnEnded)
        {
            return quiet <= options.Value.IdleWindow ? AgentSessionStatusContract.Idle : AgentSessionStatusContract.Stopped;
        }

        return quiet <= options.Value.ActiveWindow ? AgentSessionStatusContract.Running : AgentSessionStatusContract.Stopped;
    }

    private static string? FirstPrompt(IReadOnlyList<AgentEvent> events)
    {
        foreach (var agentEvent in events)
        {
            if (agentEvent is PromptSent { Text: { Length: > 0 } text })
            {
                return AgentSessionTitle.FromPrompt(text);
            }
        }

        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Scanning observed sessions of agent {AgentId} failed")]
    private partial void LogScanFailed(string agentId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading the observed log {Source} failed")]
    private partial void LogIngestFailed(string source, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Observed log {Source} of session {SessionId} was replaced or truncated; its events were not applied again")]
    private partial void LogRestarted(string source, Guid sessionId);
}
