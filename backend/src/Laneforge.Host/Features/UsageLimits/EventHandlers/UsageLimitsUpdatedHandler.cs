using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.UsageLimits.Events;

namespace Laneforge.Host.Features.UsageLimits.EventHandlers;

internal sealed class UsageLimitsUpdatedHandler(ServerEventBroadcaster broadcaster) : IEventHandler<UsageLimitsUpdated>
{
    public ValueTask HandleAsync(UsageLimitsUpdated @event, CancellationToken cancellationToken)
    {
        broadcaster.Publish(
            ServerEventTypes.UsageLimitsUpdated,
            JsonSerializer.Serialize(@event.Snapshot, LaneforgeJsonContext.Default.UsageLimitsSnapshotContract));
        return ValueTask.CompletedTask;
    }
}
