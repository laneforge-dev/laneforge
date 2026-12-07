using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Contracts.Features.PendingInputs.Models;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.PendingInputs.Events;
using Laneforge.Host.Features.PendingInputs.Services;

namespace Laneforge.Host.Features.PendingInputs.EventHandlers;

internal sealed class PendingInputChangedHandler(ServerEventBroadcaster broadcaster, PendingInputStore store)
    : IEventHandler<PendingInputChanged>
{
    public ValueTask HandleAsync(PendingInputChanged @event, CancellationToken cancellationToken)
    {
        var input = @event.Input;
        if (input.Status == PendingInputStatusContract.Open && !store.IsOpen(input.Id))
        {
            return ValueTask.CompletedTask;
        }

        broadcaster.Publish(
            ServerEventTypes.PendingInputUpdated,
            JsonSerializer.Serialize(input, LaneforgeJsonContext.Default.PendingInputContract));
        return ValueTask.CompletedTask;
    }
}
