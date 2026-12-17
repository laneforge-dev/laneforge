using Laneforge.Contracts.Events;

namespace Laneforge.App.Abstraction.Events;

internal interface IEventCollection
{
    void Add<TEvent>(TEvent @event)
        where TEvent : IEvent;

    void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent;
}
