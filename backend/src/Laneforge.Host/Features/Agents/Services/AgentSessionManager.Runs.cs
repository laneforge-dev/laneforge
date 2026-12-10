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
        AgentPrompt prompt,
        CancellationToken cancellationToken)
    {
        var startRequest = new AgentStartRequest(
            session.Cwd,
            ModeOf(session),
            resumeSessionId,
            session.ConciseResponses,
            session.CompactCommandOutput,
            attachments.EnsureSessionDirectory(session.Id));
        IAgentRun run;
        LiveAgentRun? live = null;
        try
        {
            run = await adapter.StartAsync(startRequest, cancellationToken);
            live = new LiveAgentRun(run, ModeOf(session), adapter.Vendor);
            registry.Runs[session.Id] = live;
            live.Pump = scopes.Start(() => scopes.PumpAsync(session.Id, session.RepositoryId, live));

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
        AgentPrompt prompt,
        AgentSessionStatus statusOnFailure,
        bool replaceRun,
        CancellationToken cancellationToken)
    {
        var answered = (await database.AgentSessions.FindAsync(sessionId, cancellationToken))?.LastResponseSequence;
        await ApplyEventAsync(sessionId, PromptEvent(prompt));
        try
        {
            await run.SendAsync(prompt, cancellationToken);
            await responses.MarkReadAsync(sessionId, answered, CancellationToken.None);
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
                    CancellationToken.None);
            }
        }
        catch (Exception recoveryException)
        {
            LogEventFailed(sessionId, recoveryException);
        }
    }

    public async Task HandleRunEventAsync(Guid sessionId, Guid? repositoryId, LiveAgentRun live, AgentEvent agentEvent)
    {
        if ((live.Replacing || live.ShuttingDown) && agentEvent is { Kind: AgentEventKind.Status, Status: AgentSessionStatus.Stopped })
        {
            return;
        }

        if (agentEvent.Kind == AgentEventKind.UsageLimits)
        {
            if (agentEvent.UsageLimits is { } update)
            {
                usageLimitUpdates.Publish(live.Vendor, update);
            }

            return;
        }

        if (await HandleInputEventAsync(sessionId, live, agentEvent))
        {
            return;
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
                await OnTurnEndedAsync(sessionId, live);
            }
        }
        catch (Exception exception) when (exception is StoreException or InvalidOperationException)
        {
            LogEventFailed(sessionId, exception);
        }
    }

    public async Task EndRunAsync(Guid sessionId, LiveAgentRun live)
    {
        registry.Runs.TryRemove(new KeyValuePair<Guid, LiveAgentRun>(sessionId, live));
        live.PendingInputs.Clear();
        await pendingInputs.ResolveAllAsync(sessionId, PendingInputStatus.SessionEnded);
        await live.Run.DisposeAsync();
        await PublishRuntimeChangeAsync(sessionId);
    }

    private Task PublishRuntimeChangeAsync(Guid sessionId) =>
        writer.TryTouchAsync(sessionId);

    private async Task ReplaceRunAsync(Guid sessionId)
    {
        if (!registry.Runs.TryGetValue(sessionId, out var live))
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

    private static AgentEvent PromptEvent(AgentPrompt prompt) =>
        new(AgentEventKind.Prompt, Text: prompt.Text, Attachments: prompt.References);

    private static string ModeOf(AgentSession session) => session.Mode ?? AgentModes.AcceptEdits;

    private IAgentRun? TryGetActiveRun(Guid sessionId) => TryGetActiveLive(sessionId)?.Run;

    private LiveAgentRun? TryGetActiveLive(Guid sessionId) =>
        registry.Runs.TryGetValue(sessionId, out var live) && !live.Run.HasExited ? live : null;

    private IAgentVendor FindAdapter(AgentVendor vendor) =>
        vendorCatalog.Find(vendor) ?? throw new AgentVendorNotSupportedException(vendor);
}
