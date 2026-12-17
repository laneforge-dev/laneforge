using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.IntegrationTests.Support;

internal sealed class UiConnectedClientEventStream(IClientEventStream inner, UiConnection connection) : IClientEventStream
{
    public int SubscriberCount => connection.Connected ? inner.SubscriberCount : 0;

    public IClientEventSubscription Subscribe(string? lastEventId) => inner.Subscribe(lastEventId);
}
