using Laneforge.App.Abstraction.Events;
using Laneforge.App.Metrics;

namespace Laneforge.App.Events;

[ScopedService]
internal sealed partial class EventDispatcher(IServiceProvider services, ILogger<EventDispatcher> logger)
{
    public async ValueTask DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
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
                AppMetrics.EventHandlerFailures.Add(1);
                LogHandlerFailed(handler.GetType().Name, typeof(TEvent).Name, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Event handler {HandlerName} failed for {EventName} after commit")]
    private partial void LogHandlerFailed(string handlerName, string eventName, Exception exception);
}
