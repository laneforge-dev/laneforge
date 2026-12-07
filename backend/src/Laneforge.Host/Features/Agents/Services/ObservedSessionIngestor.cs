using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed partial class ObservedSessionIngestor(
    IEnumerable<IObservedSessionSource> sources,
    ILaneforgeDatabase database,
    AgentRepositoryResolver repositoryResolver,
    AgentEventPublisher publisher,
    AgentEventPricer pricer,
    VerificationTracker verificationTracker,
    SessionRevisionService revisions,
    TimeProvider timeProvider,
    IOptions<ObservedSessionsOptions> options,
    ILogger<ObservedSessionIngestor> logger)
{
    private static readonly AgentSessionStatus[] ManagedActiveStatuses = [AgentSessionStatus.Starting, AgentSessionStatus.Running];

    private readonly Dictionary<string, ObservedFileState> _files = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _scanLock = new(1, 1);

    public async Task ScanAsync(CancellationToken cancellationToken)
    {
        await _scanLock.WaitAsync(cancellationToken);
        try
        {
            await ScanSourcesAsync(cancellationToken);
        }
        finally
        {
            _scanLock.Release();
        }
    }

    public async Task<AgentSession> TakeOverAsync(
        Guid sessionId,
        bool terminalClosed,
        string mode,
        CancellationToken cancellationToken)
    {
        await _scanLock.WaitAsync(cancellationToken);
        try
        {
            await ScanSourcesAsync(cancellationToken);

            var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            if (session.Kind != AgentSessionKind.Observed)
            {
                throw new AgentAlreadyManagedException(sessionId);
            }

            if (!terminalClosed && timeProvider.GetUtcNow() - session.UpdatedAt < options.Value.ActiveWindow)
            {
                throw new AgentSessionActiveException(sessionId);
            }

            var (repositoryId, laneId) = await repositoryResolver.ResolveAsync(session.Cwd, cancellationToken);
            var updated = await UpdateLockedAsync(
                sessionId,
                fresh => fresh with
                {
                    Kind = AgentSessionKind.Managed,
                    RepositoryId = repositoryId ?? fresh.RepositoryId,
                    LaneId = laneId,
                    Mode = mode,
                    Status = AgentSessionStatus.Stopped
                },
                cancellationToken);

            foreach (var (path, state) in _files.Where(entry => entry.Value.SessionId == sessionId).ToArray())
            {
                _files[path] = state with { SessionId = null, Status = null };
            }

            publisher.PublishSession(updated, false);
            return updated;
        }
        finally
        {
            _scanLock.Release();
        }
    }

    public async Task ReturnToTerminalAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await _scanLock.WaitAsync(cancellationToken);
        try
        {
            await ScanSourcesAsync(cancellationToken);
            var updated = await UpdateLockedAsync(
                sessionId,
                fresh => fresh with { Kind = AgentSessionKind.Observed, Status = AgentSessionStatus.Stopped },
                cancellationToken);
            publisher.PublishSession(updated, false);
        }
        finally
        {
            _scanLock.Release();
        }
    }

    private async Task ScanSourcesAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        foreach (var source in sources)
        {
            foreach (var path in source.FindLogFiles(now - options.Value.MaxAge))
            {
                try
                {
                    await ScanFileAsync(source, path, now, cancellationToken);
                }
                catch (Exception exception) when (exception is IOException
                                                      or InvalidDataException
                                                      or UnauthorizedAccessException
                                                      or StoreException)
                {
                    LogScanFailed(path, exception);
                    if (exception is InvalidDataException && !_files.ContainsKey(path) && new FileInfo(path) is { Exists: true } failed)
                    {
                        // Do not re-read and re-log an unreadable file until it changes.
                        _files[path] = new ObservedFileState(failed.Length, failed.LastWriteTimeUtc, null, null);
                    }
                }
            }
        }
    }

    private async Task ScanFileAsync(IObservedSessionSource source, string path, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var file = new FileInfo(path);
        var lastWrite = file.LastWriteTimeUtc;
        var status = now - new DateTimeOffset(lastWrite, TimeSpan.Zero) <= options.Value.ActiveWindow
            ? AgentSessionStatus.Running
            : AgentSessionStatus.Stopped;

        if (_files.TryGetValue(path, out var known) && known.Length == file.Length && known.LastWriteUtc == lastWrite)
        {
            if (known is { SessionId: { } knownSessionId } && known.Status != status)
            {
                await UpdateStatusAsync(knownSessionId, status, cancellationToken);
                _files[path] = known with { Status = status };
            }

            return;
        }

        var cursor = await database.ObservedLogCursors.FindAsync(path, cancellationToken);
        var lines = await ObservedLogReader.ReadCompleteLinesAsync(
            path,
            cursor?.Offset ?? 0,
            cursor?.BoundaryHash,
            cancellationToken);
        var chunk = source.Parse(lines.Lines);

        var session = cursor is null ? null : await database.AgentSessions.FindAsync(cursor.SessionId, cancellationToken);
        var externalSessionId = chunk.ExternalSessionId ?? session?.ExternalSessionId;
        if (externalSessionId is null)
        {
            _files[path] = new ObservedFileState(file.Length, lastWrite, null, null);
            return;
        }

        session ??= await database.AgentSessions.FindByExternalIdAsync(source.Vendor, externalSessionId, cancellationToken);

        if (session is null && await IsManagedStartPendingAsync(chunk.Cwd, cancellationToken))
        {
            return;
        }

        if (session is { Kind: AgentSessionKind.Managed })
        {
            database.ObservedLogCursors.Set(
                new ObservedLogCursor(path, session.Id, lines.NextOffset, lines.Length, now, lines.BoundaryHash),
                cursor);
            await database.SaveChangesAsync(cancellationToken);
            _files[path] = new ObservedFileState(file.Length, lastWrite, null, null);
            return;
        }

        var lastActivity = new DateTimeOffset(lastWrite, TimeSpan.Zero);
        if (lines.Restarted && session is not null)
        {
            throw new InvalidDataException(
                $"Observed log '{path}' was replaced or truncated for existing session '{session.Id}'. Clear the session cursor before retrying.");
        }

        var events = PriceEvents(chunk.Events, known?.LastUsageMessageId);
        var estimatedCost = events.Where(agentEvent => agentEvent.CostSource == CostSource.Estimated).Sum(agentEvent => agentEvent.CostUsd ?? 0);
        var previous = session;
        var createSession = session is null;
        session = session is null
            ? await BuildNewAsync(source.Vendor, externalSessionId, chunk, estimatedCost, status, file, lastActivity, cancellationToken)
            : await BuildUpdatedAsync(session, chunk, estimatedCost, status, lastActivity, cancellationToken);

        var sessionId = session.Id;
        var verification = events
            .Select(agentEvent => verificationTracker.Observe(sessionId, agentEvent))
            .LastOrDefault(outcome => outcome is not null);
        session = WithVerification(session, verification, lastActivity);

        var nextCursor = new ObservedLogCursor(path, session.Id, lines.NextOffset, lines.Length, now, lines.BoundaryHash);
        var writes = events.Select(AgentEventStoreExtensions.ToWrite).ToList();
        var changed = createSession;
        IReadOnlyList<AgentEventRecord> records;
        if (createSession)
        {
            records = await CommitAsync(session, true, writes, nextCursor, cursor, now, cancellationToken);
        }
        else
        {
            (records, session, changed) = await revisions.Locks.RunAsync(session.Id, async () =>
            {
                var stored = await database.AgentSessions.FindAsync(sessionId, cancellationToken) ?? previous!;
                var rebuilt = WithVerification(
                    await BuildUpdatedAsync(stored, chunk, estimatedCost, status, lastActivity, cancellationToken),
                    verification,
                    lastActivity);
                var hasChanged = rebuilt != stored;
                rebuilt = rebuilt with { Revision = stored.Revision + (hasChanged ? 1 : 0) };
                var committed = await CommitAsync(rebuilt, false, writes, nextCursor, cursor, now, cancellationToken);
                return (committed, rebuilt, hasChanged);
            }, cancellationToken);
        }

        if (changed)
        {
            publisher.PublishSession(session, false);
        }

        foreach (var record in records)
        {
            publisher.PublishEvent(record);
        }

        var lastUsageMessageId = events.LastOrDefault(agentEvent => agentEvent.Usage?.MessageId is not null)?.Usage?.MessageId
                                 ?? known?.LastUsageMessageId;
        _files[path] = new ObservedFileState(
            lines.HasMore ? lines.NextOffset : file.Length,
            lastWrite,
            session.Id,
            status,
            lastUsageMessageId);
    }

    private static AgentSession WithVerification(AgentSession session, VerificationOutcome? verification, DateTimeOffset lastActivity) =>
        verification is null
            ? session
            : session with
            {
                LastVerificationCommand = verification.Command,
                LastVerificationPassed = verification.Passed,
                LastVerificationAt = lastActivity
            };

    private async Task<IReadOnlyList<AgentEventRecord>> CommitAsync(
        AgentSession session,
        bool createSession,
        IReadOnlyList<AgentEventWrite> events,
        ObservedLogCursor cursor,
        ObservedLogCursor? storedCursor,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken)
    {
        if (createSession)
        {
            database.AgentSessions.Add(session);
        }
        else
        {
            database.AgentSessions.Update(session);
        }

        if (session is { LastVerificationCommand: { } command, LastVerificationPassed: { } passed, LastVerificationAt: { } finishedAt })
        {
            database.AgentSessions.SetLastVerification(session.Id, command, passed, finishedAt);
        }

        List<AgentEventRecord> records = [.. events.Select(write => database.AgentEvents.Add(session.Id, write, createdAt))];
        database.ObservedLogCursors.Set(cursor, storedCursor);
        await database.SaveChangesAsync(cancellationToken);
        return records;
    }

    private async Task<AgentSession> BuildNewAsync(
        AgentVendor vendor,
        string externalSessionId,
        ObservedLogChunk chunk,
        double estimatedCost,
        AgentSessionStatus status,
        FileInfo file,
        DateTimeOffset lastActivity,
        CancellationToken cancellationToken)
    {
        var (repositoryId, laneId) = await repositoryResolver.ResolveAsync(chunk.Cwd, cancellationToken);
        return new AgentSession(
            Guid.NewGuid(),
            AgentSessionKind.Observed,
            vendor,
            repositoryId,
            laneId,
            externalSessionId,
            chunk.Cwd ?? string.Empty,
            null,
            status,
            chunk.Title ?? FirstPrompt(chunk),
            chunk.TotalCostUsd ?? (estimatedCost > 0 ? estimatedCost : null),
            new DateTimeOffset(file.CreationTimeUtc, TimeSpan.Zero),
            lastActivity,
            chunk.TotalCostUsd is null && estimatedCost > 0);
    }

    private async Task<AgentSession> BuildUpdatedAsync(
        AgentSession session,
        ObservedLogChunk chunk,
        double estimatedCost,
        AgentSessionStatus status,
        DateTimeOffset lastActivity,
        CancellationToken cancellationToken)
    {
        var cwd = chunk.Cwd ?? session.Cwd;
        var (repositoryId, laneId) = session.RepositoryId is null || cwd != session.Cwd
            ? await repositoryResolver.ResolveAsync(cwd, cancellationToken)
            : (session.RepositoryId, session.LaneId);

        var updated = session with
        {
            Cwd = cwd,
            RepositoryId = repositoryId,
            LaneId = laneId,
            Status = status,
            Title = chunk.Title ?? session.Title ?? FirstPrompt(chunk),
            TotalCostUsd = chunk.TotalCostUsd ?? AddEstimate(session, estimatedCost),
            CostEstimated = chunk.TotalCostUsd is null && (session.CostEstimated || (session.TotalCostUsd is null && estimatedCost > 0)),
            UpdatedAt = lastActivity
        };

        return updated;
    }

    private Task<AgentSession> UpdateLockedAsync(
        Guid sessionId,
        Func<AgentSession, AgentSession> change,
        CancellationToken cancellationToken) =>
        revisions.Locks.RunAsync(sessionId, async () =>
        {
            var fresh = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
            var updated = change(fresh) with { Revision = fresh.Revision + 1 };
            database.AgentSessions.Update(updated);
            await database.SaveChangesAsync(cancellationToken);
            return updated;
        }, cancellationToken);

    private async Task UpdateStatusAsync(Guid sessionId, AgentSessionStatus status, CancellationToken cancellationToken)
    {
        if (await database.AgentSessions.FindAsync(sessionId, cancellationToken) is { Kind: AgentSessionKind.Observed } session
            && session.Status != status)
        {
            var updated = await UpdateLockedAsync(sessionId, fresh => fresh with { Status = status }, cancellationToken);
            publisher.PublishSession(updated, false);
        }
    }

    private List<AgentEvent> PriceEvents(IReadOnlyList<AgentEvent> events, string? lastUsageMessageId)
    {
        List<AgentEvent> priced = [];
        var firstUsage = true;
        foreach (var agentEvent in events)
        {
            if (agentEvent.Usage is { } usage)
            {
                var repeated = firstUsage && usage.MessageId is not null && usage.MessageId == lastUsageMessageId;
                firstUsage = false;
                if (repeated)
                {
                    continue;
                }
            }

            priced.Add(pricer.Price(agentEvent));
        }

        return priced;
    }

    private static double? AddEstimate(AgentSession session, double estimatedCost)
    {
        if (estimatedCost <= 0 || (!session.CostEstimated && session.TotalCostUsd is not null))
        {
            return session.TotalCostUsd;
        }

        return (session.TotalCostUsd ?? 0) + estimatedCost;
    }

    private async Task<bool> IsManagedStartPendingAsync(string? cwd, CancellationToken cancellationToken) =>
        cwd is not null
        && (await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken)).Any(session =>
            session.Kind == AgentSessionKind.Managed
            && session.ExternalSessionId is null
            && ManagedActiveStatuses.Contains(session.Status)
            && string.Equals(session.Cwd, cwd, StringComparison.Ordinal));

    private static string? FirstPrompt(ObservedLogChunk chunk)
    {
        var prompt = chunk.Events.FirstOrDefault(agentEvent => agentEvent.Kind == AgentEventKind.Prompt)?.Text?.Trim();
        if (prompt is null)
        {
            return null;
        }

        return AgentSessionTitle.FromPrompt(prompt);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Reading the agent log {Path} failed")]
    private partial void LogScanFailed(string path, Exception exception);
}
