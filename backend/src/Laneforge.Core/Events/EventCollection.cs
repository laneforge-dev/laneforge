namespace Laneforge.Core.Events;

[ScopedService(typeof(IEventCollection), asSelf: true)]
internal sealed class EventCollection : IEventCollection
{
    private readonly List<CollectedEvent> _events = [];

    public void AddEvent<TEvent>(TEvent @event)
        where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(@event);
        _events.Add(new CollectedEvent(@event, (dispatcher, cancellationToken) => dispatcher.DispatchAsync(@event, cancellationToken)));
    }

    public IReadOnlyList<CollectedEvent> Pop()
    {
        CollectedEvent[] events = [.. _events];
        _events.Clear();
        return events;
    }
}
