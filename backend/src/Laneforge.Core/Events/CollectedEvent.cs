namespace Laneforge.Core.Events;

internal sealed record CollectedEvent(IEvent Event, Func<EventDispatcher, CancellationToken, Task> DispatchAsync);
