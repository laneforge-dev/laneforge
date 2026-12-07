using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Laneforge.Core.Events;

[ScopedService]
internal sealed partial class EventDispatcher(IServiceProvider services, ILogger<EventDispatcher> logger)
{
    public async Task DispatchAsync(IReadOnlyList<CollectedEvent> events, CancellationToken cancellationToken)
    {
        foreach (var collected in events)
        {
            await collected.DispatchAsync(this, cancellationToken);
        }
    }

    public async Task DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        foreach (var handler in services.GetServices<IEventHandler<TEvent>>())
        {
            try
            {
                await handler.HandleAsync(@event, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogHandlerFailed(handler.GetType().Name, typeof(TEvent).Name, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Event handler {HandlerName} failed for {EventName}")]
    private partial void LogHandlerFailed(string handlerName, string eventName, Exception exception);
}
