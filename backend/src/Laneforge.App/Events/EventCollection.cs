using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Events;

internal sealed class EventCollection : IEventCollection
{
    private readonly List<CollectedEvent> _events = [];
    private readonly List<IClientEventPublication> _clientEvents = [];

    public int Count => _events.Count;

    public int ClientEventCount => _clientEvents.Count;

    public void Add<TEvent>(TEvent @event)
        where TEvent : IEvent =>
        _events.Add(new CollectedEvent(@event, (dispatcher, cancellationToken) => dispatcher.DispatchAsync(@event, cancellationToken)));

    public void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent
    {
        if (clientEvent is ICoalescingClientEvent coalescing)
        {
            for (var i = 0; i < _clientEvents.Count; i++)
            {
                if (_clientEvents[i].Replaces(coalescing))
                {
                    _clientEvents[i] = new ClientEventPublication<TEvent>(clientEvent);
                    return;
                }
            }
        }

        _clientEvents.Add(new ClientEventPublication<TEvent>(clientEvent));
    }

    public void PublishTo(IClientEventPublisher publisher)
    {
        for (var i = 0; i < _clientEvents.Count; i++)
        {
            _clientEvents[i].PublishTo(publisher);
        }

        _clientEvents.Clear();
    }

    public async ValueTask DispatchAsync(EventDispatcher dispatcher, CancellationToken cancellationToken)
    {
        CollectedEvent[] events = [.. _events];
        _events.Clear();
        for (var i = 0; i < events.Length; i++)
        {
            await events[i].DispatchAsync(dispatcher, cancellationToken);
        }
    }

    public void Clear()
    {
        _events.Clear();
        _clientEvents.Clear();
    }
}
