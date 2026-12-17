using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.UnitTests.Events;

internal sealed class OrderedTestEventHandler(List<string> log) : IEventHandler<OrderedTestEvent>
{
    public ValueTask HandleAsync(OrderedTestEvent @event, CancellationToken cancellationToken)
    {
        log.Add($"handled {@event.Value}");
        return ValueTask.CompletedTask;
    }
}
