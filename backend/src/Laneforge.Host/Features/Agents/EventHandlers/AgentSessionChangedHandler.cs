using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.LiveSessions.Services;

namespace Laneforge.Host.Features.Agents.EventHandlers;

internal sealed class AgentSessionChangedHandler(
    ServerEventBroadcaster broadcaster,
    AgentRunRegistry runs,
    LiveSessionRegistry liveSessions) : IEventHandler<AgentSessionChanged>
{
    public ValueTask HandleAsync(AgentSessionChanged @event, CancellationToken cancellationToken)
    {
        var session = @event.Session;
        broadcaster.Publish(
            ServerEventTypes.AgentUpdated,
            JsonSerializer.Serialize(
                session.ToContract(runs.IsLive(session.Id), liveSessions),
                LaneforgeJsonContext.Default.AgentSessionContract));
        return ValueTask.CompletedTask;
    }
}
