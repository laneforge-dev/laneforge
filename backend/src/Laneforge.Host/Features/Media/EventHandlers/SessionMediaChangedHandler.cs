using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Media.Events;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.Media.Extensions;
using Laneforge.Host.Features.Media.Services;

namespace Laneforge.Host.Features.Media.EventHandlers;

internal sealed class SessionMediaChangedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<SessionMediaChanged>
{
    public ValueTask HandleAsync(SessionMediaChanged @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.AgentMediaUpdated,
            JsonSerializer.Serialize(
                @event.Media.ToContract(MediaFiles.IsMissing(@event.Media)),
                LaneforgeJsonContext.Default.AgentMediaContract));
        return ValueTask.CompletedTask;
    }
}
