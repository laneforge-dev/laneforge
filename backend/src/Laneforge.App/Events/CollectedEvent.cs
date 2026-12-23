using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.Events;

internal readonly record struct CollectedEvent(IEvent Event, Func<EventDispatcher, CancellationToken, ValueTask> DispatchAsync);
