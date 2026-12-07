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
            await PublishRuntimeChangeAsync(session.Id);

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

            if (exception is AgentExecutableNotFoundException
                or AgentStartFailedException
                or InvalidOperationException
                or System.ComponentModel.Win32Exception)
            {
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Error, Text: exception.Message, IsError: true));
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Failed));
            }

            throw;
        }

        if (run.ExternalSessionId is { } externalSessionId && externalSessionId != session.ExternalSessionId)
        {
            await ApplyEventAsync(
                session.Id,
                new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Starting, ExternalSessionId: externalSessionId));
        }

        await SendToRunAsync(session.Id, run, prompt, cancellationToken);
    }

    private async Task SendToRunAsync(Guid sessionId, IAgentRun run, string prompt, CancellationToken cancellationToken)
    {
        pendingInputs.ResolveAll(sessionId, PendingInputStatus.AnsweredElsewhere, kind => kind == PendingInputKind.Idle);
        await ApplyEventAsync(sessionId, new AgentEvent(AgentEventKind.Prompt, Text: prompt));
        await run.SendAsync(prompt, cancellationToken);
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
        revisions.BumpAndPublishAsync(sessionId, () => IsLive(sessionId), CancellationToken.None);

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
