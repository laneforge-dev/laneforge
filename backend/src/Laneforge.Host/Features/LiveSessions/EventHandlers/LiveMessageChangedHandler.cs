using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.LiveSessions.Events;
using Laneforge.Host.Features.LiveSessions.Extensions;

namespace Laneforge.Host.Features.LiveSessions.EventHandlers;

internal sealed class LiveMessageChangedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<LiveMessageChanged>
{
    public ValueTask HandleAsync(LiveMessageChanged @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.AgentMessageUpdated,
            JsonSerializer.Serialize(
                new AgentMessageUpdatedContract(@event.Message.SessionId, @event.Message.ToContract(@event.State, @event.UpdatedAt)),
                LaneforgeJsonContext.Default.AgentMessageUpdatedContract));
        return ValueTask.CompletedTask;
    }
}
