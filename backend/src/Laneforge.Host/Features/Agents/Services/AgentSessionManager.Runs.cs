using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Models;

namespace Laneforge.Host.Features.Agents.Services;

internal sealed partial class AgentSessionManager
{
    private async Task LaunchAndSendAsync(
        AgentSession session,
        IAgentVendor adapter,
        string? resumeSessionId,
        string prompt,
        CancellationToken cancellationToken)
    {
        var startRequest = new AgentStartRequest(
            session.Cwd,
            ModeOf(session),
            resumeSessionId,
            session.ConciseResponses,
            session.CompactCommandOutput);
        IAgentRun run;
        LiveAgentRun? live = null;
        try
        {
            run = await adapter.StartAsync(startRequest, cancellationToken);
            live = new LiveAgentRun(run, ModeOf(session));
            _runs[session.Id] = live;
            live.Pump = Task.Run(() => PumpAsync(session.Id, session.RepositoryId, live), CancellationToken.None);

            if (run is IInitializableAgentRun initializable)
            {
                await initializable.InitializeAsync(startRequest, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            if (live is not null)
            {
                await ReplaceRunAsync(session.Id);
            }

            if (exception is OperationCanceledException)
            {
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Stopped));
            }
            else
            {
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Error, Text: exception.Message, IsError: true));
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Failed));
            }

            throw;
        }

        await PublishRuntimeChangeAsync(session.Id);

        if (run.ExternalSessionId is { } externalSessionId && externalSessionId != session.ExternalSessionId)
        {
            await ApplyEventAsync(
                session.Id,
                new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Starting, ExternalSessionId: externalSessionId));
        }

        await SendToRunAsync(session.Id, run, prompt, AgentSessionStatus.Failed, true, cancellationToken);
    }

    private async Task SendToRunAsync(
        Guid sessionId,
        IAgentRun run,
        string prompt,
        AgentSessionStatus statusOnFailure,
        bool replaceRun,
        CancellationToken cancellationToken)
    {
        var idleInputs = pendingInputs.OpenFor(sessionId)
            .Where(entry => entry.Request.Kind == PendingInputKind.Idle)
            .Select(entry => entry.Id)
            .ToArray();
        await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.Prompt, Text: prompt));
        try
        {
            await run.SendAsync(prompt, cancellationToken);
            foreach (var idleInput in idleInputs)
            {
                pendingInputs.Resolve(idleInput, PendingInputStatus.AnsweredElsewhere);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await RecoverFromSendFailureAsync(sessionId, exception, statusOnFailure, replaceRun);
            throw new AgentSendFailedException(exception.Message);
        }
    }

    private async Task RecoverFromSendFailureAsync(Guid sessionId, Exception exception, AgentSessionStatus statusOnFailure, bool replaceRun)
    {
        try
        {
            if (replaceRun)
            {
                await ReplaceRunAsync(sessionId);
            }

            await ApplyEventAsync(
                sessionId,
                new AgentEvent(AgentEventKind.Error, Text: $"Message could not be sent: {exception.Message}", IsError: true));
            if (statusOnFailure != AgentSessionStatus.Running)
            {
                var now = timeProvider.GetUtcNow();
                await writer.UpdateAsync(
                    sessionId,
                    session => session.Status == AgentSessionStatus.Running
                        ? session with { Status = statusOnFailure, UpdatedAt = now }
                        : session,
                    CancellationToken.None,
                    () => IsLive(sessionId));
            }
        }
        catch (Exception recoveryException)
        {
            LogEventFailed(sessionId, recoveryException);
        }
    }

    private async Task PumpAsync(Guid sessionId, Guid? repositoryId, LiveAgentRun live)
    {
        try
        {
            await foreach (var agentEvent in live.Run.Events.ReadAllAsync())
            {
                if (live.Replacing && agentEvent is { Kind: AgentEventKind.Status, Status: AgentSessionStatus.Stopped })
                {
                    continue;
                }

                if (HandleInputEvent(sessionId, live, agentEvent))
                {
                    continue;
                }

                try
                {
                    await ApplyEventAsync(sessionId, agentEvent);
                    if (agentEvent.Kind == AgentEventKind.FileChange && repositoryId is { } id)
                    {
                        radarRefreshRequests.Request(id);
                    }

                    if (agentEvent is { Kind: AgentEventKind.Status, Status: AgentSessionStatus.Idle } && !live.Replacing)
                    {
                        OnTurnEnded(sessionId, live);
                    }
                }
                catch (Exception exception) when (exception is StoreException or InvalidOperationException)
                {
                    LogEventFailed(sessionId, exception);
                }
            }
        }
        finally
        {
            _runs.TryRemove(new KeyValuePair<Guid, LiveAgentRun>(sessionId, live));
            live.PendingInputs.Clear();
            pendingInputs.ResolveAll(sessionId, PendingInputStatus.SessionEnded);
            await live.Run.DisposeAsync();
            await PublishRuntimeChangeAsync(sessionId);
        }
    }

    private Task PublishRuntimeChangeAsync(Guid sessionId) =>
        writer.TryTouchAsync(sessionId, () => IsLive(sessionId));

    private async Task ReplaceRunAsync(Guid sessionId)
    {
        if (!_runs.TryGetValue(sessionId, out var live))
        {
            return;
        }

        if (!live.Run.HasExited)
        {
            live.Replacing = true;
            await live.Run.StopAsync(CancellationToken.None);
        }

        await live.Pump;
    }

    private static string ModeOf(AgentSession session) => session.Mode ?? AgentModes.AcceptEdits;

    private IAgentRun? TryGetActiveRun(Guid sessionId) => TryGetActiveLive(sessionId)?.Run;

    private LiveAgentRun? TryGetActiveLive(Guid sessionId) =>
        _runs.TryGetValue(sessionId, out var live) && !live.Run.HasExited ? live : null;

    private IAgentVendor FindAdapter(AgentVendor vendor) =>
        vendorCatalog.Find(vendor) ?? throw new AgentVendorNotSupportedException(vendor);
}
