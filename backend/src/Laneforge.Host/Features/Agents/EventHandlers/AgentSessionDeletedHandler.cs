using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.Features.Agents.EventHandlers;

internal sealed class AgentSessionDeletedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<AgentSessionDeleted>
{
    public ValueTask HandleAsync(AgentSessionDeleted @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.AgentDeleted,
            JsonSerializer.Serialize(new AgentDeletedContract(@event.SessionId), LaneforgeJsonContext.Default.AgentDeletedContract));
        return ValueTask.CompletedTask;
    }
}
