using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;

namespace Laneforge.App.UnitTests.Events;

internal sealed class LoggingPublisher(List<string> log) : IClientEventPublisher
{
    public void Publish<TEvent>(TEvent clientEvent)
        where TEvent : IClientEvent =>
        log.Add($"published {clientEvent.Type}");
}
