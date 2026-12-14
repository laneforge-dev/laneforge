using Laneforge.Contracts.Events;

namespace Laneforge.App.Abstraction.Events;

internal interface IClientEventPublisher
{
    void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent;
}
