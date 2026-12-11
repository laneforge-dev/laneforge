using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.Attachments;
using Laneforge.Core.Lanes;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.Costs.Services;
using Laneforge.Host.Features.LaneDeletions.Services;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.Media.Services;
using Laneforge.Host.Features.PendingInputs.Services;
using Laneforge.Host.Features.Radar.Services;
using Laneforge.Host.Features.UsageLimits.Services;

namespace Laneforge.Host.Features.Agents.Services;

[ScopedService]
internal sealed partial class AgentSessionManager(
    AgentRunRegistry registry,
    AgentLifecycleLocks lifecycleLocks,
    AgentSessionScopes scopes,
    AgentVendorCatalog vendorCatalog,
    ILaneforgeDatabase database,
    IEventCollection events,
    LaneManager laneManager,
    RadarRefreshRequests radarRefreshRequests,
    UsageLimitUpdates usageLimitUpdates,
    RadarWorktreeWatcher radarWatcher,
    AgentEventPricer pricer,
    BudgetSettingsService budgets,
    LiveSessionRegistry liveSessions,
    PendingInputService pendingInputs,
    ObservedSessionIngestor ingestor,
    VerificationTracker verificationTracker,
    IClaudeTerminalProcesses terminalProcesses,
    AgentSessionWriter writer,
    AgentResponseTracker responses,
    AttachmentStore attachments,
    AgentAttachmentPlanner attachmentPlanner,
    AgentEventMediaRegistrar mediaRegistrar,
    LaneDeletionSignals deletionSignals,
    TimeProvider timeProvider,
    ILogger<AgentSessionManager> logger)
{
    private static readonly AgentSessionStatus[] ActiveStatuses =
        [AgentSessionStatus.Starting, AgentSessionStatus.Running, AgentSessionStatus.Idle];

    public bool IsLive(Guid sessionId) => registry.IsLive(sessionId);

    public async Task<AgentSessionContract> GetContractAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await database.AgentSessions.GetRequiredAsync(sessionId, cancellationToken);
        return session.ToContract(IsLive(sessionId), liveSessions);
    }

    public async Task MarkInterruptedSessionsStoppedAsync(CancellationToken cancellationToken)
    {
        foreach (var session in await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken))
        {
            if (session.Kind == AgentSessionKind.Managed && ActiveStatuses.Contains(session.Status) && !IsLive(session.Id))
            {
                var status = session is { Status: AgentSessionStatus.Idle, ExternalSessionId: not null }
                    ? AgentSessionStatus.Resumable
                    : AgentSessionStatus.Stopped;
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Status, Status: status));
            }
        }
    }

    public async Task StopAllAsync(CancellationToken cancellationToken)
    {
        await Task.WhenAll(registry.Runs.Values.Select(async live =>
        {
            try
            {
                live.ShuttingDown = true;
                await live.Run.StopAsync(cancellationToken);
                await live.Pump.WaitAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is OperationCanceledException or InvalidOperationException)
            {
                LogStopFailed(exception);
            }
        }));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Storing an event of agent session {SessionId} failed")]
    private partial void LogEventFailed(Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stopping an agent failed")]
    private partial void LogStopFailed(Exception exception);
}
