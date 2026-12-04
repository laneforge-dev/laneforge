using System.Collections.Concurrent;
using Laneforge.Core.Agents.Common;
using Laneforge.Core.Agents.Exceptions;
using Laneforge.Core.Lanes;
using Laneforge.Host.Features.Agents.Exceptions;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Models;
using Laneforge.Host.Features.Costs.Services;
using Laneforge.Host.Features.LiveSessions.Services;
using Laneforge.Host.Features.PendingInputs.Services;
using Laneforge.Host.Features.Radar.Services;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed partial class AgentSessionManager(
    AgentVendorCatalog vendorCatalog,
    ILaneforgeDatabase database,
    LaneManager laneManager,
    RadarRefreshRequests radarRefreshRequests,
    RadarWorktreeWatcher radarWatcher,
    AgentEventPublisher publisher,
    AgentEventPricer pricer,
    BudgetSettingsService budgets,
    LiveSessionRegistry liveSessions,
    PendingInputService pendingInputs,
    ObservedSessionIngestor ingestor,
    VerificationTracker verificationTracker,
    IClaudeTerminalProcesses terminalProcesses,
    TimeProvider timeProvider,
    ILogger<AgentSessionManager> logger)
{
    private static readonly AgentSessionStatus[] ActiveStatuses =
        [AgentSessionStatus.Starting, AgentSessionStatus.Running, AgentSessionStatus.Idle];

    private readonly ConcurrentDictionary<Guid, LiveAgentRun> _runs = new();
    private readonly SessionLockPool _eventLocks = new();
    private readonly SessionLockPool _lifecycleLocks = new();

    public bool IsLive(Guid sessionId) => _runs.ContainsKey(sessionId);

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
                await ApplyEventAsync(session.Id, new AgentEvent(AgentEventKind.Status, Status: AgentSessionStatus.Stopped));
            }
        }
    }

    public async Task StopAllAsync(CancellationToken cancellationToken)
    {
        await Task.WhenAll(_runs.Values.Select(async live =>
        {
            try
            {
                await live.Run.StopAsync(cancellationToken);
                await live.Pump.WaitAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is OperationCanceledException or InvalidOperationException)
            {
                LogStopFailed(exception);
            }
        }));
    }

    private void PublishSession(AgentSession session) => publisher.PublishSession(session, IsLive(session.Id));

    [LoggerMessage(Level = LogLevel.Error, Message = "Storing an event of agent session {SessionId} failed")]
    private partial void LogEventFailed(Guid sessionId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Stopping an agent failed")]
    private partial void LogStopFailed(Exception exception);
}
