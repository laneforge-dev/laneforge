namespace Laneforge.Core.Abstraction.Events;

internal interface IEventCollection
{
    void AddEvent<TEvent>(TEvent @event)
        where TEvent : IEvent;
}
