using System.Net.ServerSentEvents;

namespace Laneforge.Host.Features.Events.Services;

[SingletonService]
internal sealed class ServerEventBroadcaster
{
    private readonly Lock _lock = new();
    private ServerEventSubscription[] _subscriptions = [];

    public int SubscriberCount => Volatile.Read(ref _subscriptions).Length;

    public ServerEventSubscription Subscribe()
    {
        var subscription = new ServerEventSubscription(Unsubscribe);
        lock (_lock)
        {
            _subscriptions = [.. _subscriptions, subscription];
        }

        return subscription;
    }

    public void Publish(string eventType, string data)
    {
        var item = new SseItem<string>(data, eventType);
        foreach (var subscription in Volatile.Read(ref _subscriptions))
        {
            subscription.Publish(item);
        }
    }

    private void Unsubscribe(ServerEventSubscription subscription)
    {
        lock (_lock)
        {
            _subscriptions = [.. _subscriptions.Where(existing => !ReferenceEquals(existing, subscription))];
        }
    }
}
