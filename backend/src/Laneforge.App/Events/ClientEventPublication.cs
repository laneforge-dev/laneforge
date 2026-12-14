using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Events;

internal sealed class ClientEventPublication<TEvent>(TEvent clientEvent) : IClientEventPublication
    where TEvent : IClientEvent
{
    public bool Replaces(ICoalescingClientEvent candidate) =>
        clientEvent is ICoalescingClientEvent coalescing
        && string.Equals(coalescing.Type, candidate.Type, StringComparison.Ordinal)
        && string.Equals(coalescing.CoalescingKey, candidate.CoalescingKey, StringComparison.Ordinal);

    public void PublishTo(IClientEventPublisher publisher) => publisher.Publish(clientEvent);
}
