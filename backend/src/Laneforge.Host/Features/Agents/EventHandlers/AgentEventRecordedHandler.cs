using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Agents.Events;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.Features.Agents.EventHandlers;

internal sealed class AgentEventRecordedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<AgentEventRecorded>
{
    public ValueTask HandleAsync(AgentEventRecorded @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.AgentEvent,
            JsonSerializer.Serialize(@event.Record.ToContract(), LaneforgeJsonContext.Default.AgentEventContract));
        return ValueTask.CompletedTask;
    }
}
