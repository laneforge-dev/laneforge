namespace Laneforge.Core.UnitTests.Fakes;

internal sealed class DelegateEventHandler<TEvent>(Func<TEvent, ValueTask> handle) : IEventHandler<TEvent>
    where TEvent : IEvent
{
    public ValueTask HandleAsync(TEvent @event, CancellationToken cancellationToken) => handle(@event);
}
