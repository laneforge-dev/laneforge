using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Agents.Observed;
using Laneforge.Core.Agents.Observed.Models;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.Costs.Services;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Agents.Services;

[ScopedService]
internal sealed partial class ObservedSessionIngestor(
    ObservedSessionFiles files,
    IEnumerable<IObservedSessionSource> sources,
    ILaneforgeDatabase database,
    AgentRepositoryResolver repositoryResolver,
    IEventCollection eventCollection,
    AgentEventPricer pricer,
    VerificationTracker verificationTracker,
    AgentSessionWriter writer,
    AgentResponseTracker responses,
    AgentEventMediaRegistrar mediaRegistrar,
    TimeProvider timeProvider,
    IOptions<ObservedSessionsOptions> options,
    ILogger<ObservedSessionIngestor> logger)
{
    private static readonly AgentSessionStatus[] ManagedActiveStatuses = [AgentSessionStatus.Starting, AgentSessionStatus.Running];

    public async Task ScanAsync(CancellationToken cancellationToken)
    {
        await files.ScanLock.WaitAsync(cancellationToken);
        try
        {
            await ScanSourcesAsync(cancellationToken);
        }
        finally
        {
            files.ScanLock.Release();
        }
    }

    public async Task<AgentSession> TakeOverAsync(
        Guid sessionId,
        bool terminalClosed,
        string mode,
        CancellationToken cancellationToken)
    {
        await files.ScanLock.WaitAsync(cancellationToken);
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
            var updated = await writer.UpdateAsync(
                              sessionId,
                              fresh => fresh with
                              {
                                  Kind = AgentSessionKind.Managed,
                                  RepositoryId = repositoryId ?? fresh.RepositoryId,
                                  LaneId = laneId,
                                  Mode = mode,
                                  Status = AgentSessionStatus.Resumable
                              },
                              cancellationToken)
                          ?? throw new AgentNotFoundException(sessionId);

            foreach (var (path, state) in files.States.Where(entry => entry.Value.SessionId == sessionId).ToArray())
            {
                files.States[path] = state with { SessionId = null, Status = null };
            }

            return updated;
        }
        finally
        {
            files.ScanLock.Release();
        }
    }

    public async Task ReturnToTerminalAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        await files.ScanLock.WaitAsync(cancellationToken);
        try
        {
            await ScanSourcesAsync(cancellationToken);
            await writer.UpdateAsync(
                sessionId,
                fresh => fresh with { Kind = AgentSessionKind.Observed, Status = AgentSessionStatus.Stopped },
                cancellationToken);
        }
        finally
        {
            files.ScanLock.Release();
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
                    if (exception is InvalidDataException && !files.States.ContainsKey(path) && new FileInfo(path) is { Exists: true } failed)
                    {
                        // Do not re-read and re-log an unreadable file until it changes.
                        files.States[path] = new ObservedFileState(failed.Length, failed.LastWriteTimeUtc, null, null);
                    }
                }
            }
        }
    }

    private async Task ScanFileAsync(IObservedSessionSource source, string path, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var file = new FileInfo(path);
        var lastWrite = file.LastWriteTimeUtc;
        if (files.States.TryGetValue(path, out var known) && known.Length == file.Length && known.LastWriteUtc == lastWrite)
        {
            var current = StatusAt(known.TurnEnded, lastWrite, now);
            if (known is { SessionId: { } knownSessionId } && known.Status != current)
            {
                await UpdateStatusAsync(knownSessionId, current, cancellationToken);
                files.States[path] = known with { Status = current };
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
            files.States[path] = new ObservedFileState(file.Length, lastWrite, null, null);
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
            files.States[path] = new ObservedFileState(file.Length, lastWrite, null, null);
            return;
        }

        var turnEnded = chunk.TurnPhase switch
        {
            ObservedTurnPhase.Ended => true,
            ObservedTurnPhase.Open => false,
            _ => known is { SessionId: not null } ? known.TurnEnded : session?.Status == AgentSessionStatus.Idle
        };
        var status = StatusAt(turnEnded, lastWrite, now);
        var lastActivity = new DateTimeOffset(lastWrite, TimeSpan.Zero);
        if (lines.Restarted && session is not null)
        {
            throw new InvalidDataException(
                $"Observed log '{path}' was replaced or truncated for existing session '{session.Id}'. Clear the session cursor before retrying.");
        }

        var events = PriceEvents(chunk.Events, known?.LastUsageMessageId);
        var estimatedCost = events.Where(agentEvent => agentEvent.CostSource == CostSource.Estimated).Sum(agentEvent => agentEvent.CostUsd ?? 0);
        var newSession = session is null
            ? await BuildNewAsync(source.Vendor, externalSessionId, chunk, estimatedCost, status, file, lastActivity, cancellationToken)
            : null;
        var sessionId = newSession?.Id ?? session!.Id;
        var verification = events
            .Select(agentEvent => verificationTracker.Observe(sessionId, agentEvent))
            .LastOrDefault(outcome => outcome is not null);

        var nextCursor = new ObservedLogCursor(path, sessionId, lines.NextOffset, lines.Length, now, lines.BoundaryHash);
        var media = await mediaRegistrar.PrepareAsync(events, cancellationToken);
        async Task AddEventsAndCursorAsync()
        {
            foreach (var agentEvent in await mediaRegistrar.AttachAsync(sessionId, events, media, cancellationToken))
            {
                eventCollection.AddEvent(new AgentEventRecorded(database.AgentEvents.Add(sessionId, agentEvent.ToWrite(), now)));
            }

            database.ObservedLogCursors.Set(nextCursor, cursor);
        }

        if (newSession is not null)
        {
            await AddEventsAndCursorAsync();
            await writer.AddAsync(WithVerification(newSession, verification, lastActivity), cancellationToken);
        }
        else
        {
            await writer.UpdateAsync(
                sessionId,
                async fresh =>
                {
                    var updated = WithVerification(
                        await BuildUpdatedAsync(fresh, chunk, estimatedCost, status, lastActivity, cancellationToken),
                        verification,
                        lastActivity);
                    await AddEventsAndCursorAsync();
                    return events.Any(agentEvent => agentEvent.Kind == AgentEventKind.Prompt)
                        ? updated.MarkResponseRead()
                        : updated;
                },
                cancellationToken);
        }

        var importing = newSession is not null || known?.Importing == true;
        if (chunk.TurnCompleted)
        {
            await responses.RecordCompletedTurnAsync(
                sessionId,
                importing && status == AgentSessionStatus.Stopped,
                cancellationToken);
        }

        var lastUsageMessageId = events.LastOrDefault(agentEvent => agentEvent.Usage?.MessageId is not null)?.Usage?.MessageId
                                 ?? known?.LastUsageMessageId;
        files.States[path] = new ObservedFileState(
            lines.HasMore ? lines.NextOffset : file.Length,
            lastWrite,
            sessionId,
            status,
            lastUsageMessageId,
            importing && lines.HasMore,
            turnEnded);
    }

    private AgentSessionStatus StatusAt(bool turnEnded, DateTime lastWrite, DateTimeOffset now)
    {
        var quiet = now - new DateTimeOffset(lastWrite, TimeSpan.Zero);
        if (turnEnded)
        {
            return quiet <= options.Value.IdleWindow ? AgentSessionStatus.Idle : AgentSessionStatus.Stopped;
        }

        return quiet <= options.Value.ActiveWindow ? AgentSessionStatus.Running : AgentSessionStatus.Stopped;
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

    private async Task UpdateStatusAsync(Guid sessionId, AgentSessionStatus status, CancellationToken cancellationToken) =>
        await writer.UpdateAsync(
            sessionId,
            fresh => fresh.Kind == AgentSessionKind.Observed ? fresh with { Status = status } : fresh,
            cancellationToken);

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
