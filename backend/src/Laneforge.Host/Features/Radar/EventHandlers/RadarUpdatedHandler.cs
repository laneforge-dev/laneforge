using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.Radar.Events;

namespace Laneforge.Host.Features.Radar.EventHandlers;

internal sealed class RadarUpdatedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<RadarUpdated>
{
    public ValueTask HandleAsync(RadarUpdated @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.RadarUpdated,
            JsonSerializer.Serialize(@event.Snapshot, LaneforgeJsonContext.Default.RadarSnapshotContract));
        return ValueTask.CompletedTask;
    }
}
