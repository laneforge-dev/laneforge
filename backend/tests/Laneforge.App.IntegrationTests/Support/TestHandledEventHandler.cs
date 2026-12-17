using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.IntegrationTests.Support;

internal sealed class TestHandledEventHandler(TestHandledEventLog log) : IEventHandler<TestHandledEvent>
{
    public ValueTask HandleAsync(TestHandledEvent @event, CancellationToken cancellationToken)
    {
        log.Handled.Add(@event.Value);
        return ValueTask.CompletedTask;
    }
}
