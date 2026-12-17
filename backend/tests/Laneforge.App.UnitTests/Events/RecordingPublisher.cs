using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;

namespace Laneforge.App.UnitTests.Events;

internal sealed class RecordingPublisher : IClientEventPublisher
{
    public List<IClientEvent> Published { get; } = [];

    public void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent =>
        Published.Add(clientEvent);
}
