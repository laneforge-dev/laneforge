using Laneforge.App.Metrics;
using Laneforge.Common.Abstraction.Errors;
using Mediator;

namespace Laneforge.App.Mediator;

internal sealed partial class ObservabilityBehaviour<TMessage, TResponse>(
    ILogger<ObservabilityBehaviour<TMessage, TResponse>> logger,
    TimeProvider time) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private static readonly string MessageName = typeof(TMessage).Name;
    private static readonly KeyValuePair<string, object?> MessageTag = new("message", MessageName);

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();
        try
        {
            var response = await next(message, cancellationToken);
            var elapsed = time.GetElapsedTime(started).TotalMilliseconds;
            AppMetrics.HandlerDuration.Record(elapsed, MessageTag, HandlerOutcomeTags.Ok);
            LogSucceeded(MessageName, elapsed);
            return response;
        }
        catch (Exception exception) when (exception is ILaneforgeException)
        {
            AppMetrics.HandlerDuration.Record(time.GetElapsedTime(started).TotalMilliseconds, MessageTag, HandlerOutcomeTags.Rejected);
            LogRejected(MessageName, exception.Message);
            throw;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            AppMetrics.HandlerDuration.Record(time.GetElapsedTime(started).TotalMilliseconds, MessageTag, HandlerOutcomeTags.Failed);
            LogFailed(MessageName, exception);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "{Message} handled in {Elapsed} ms")]
    private partial void LogSucceeded(string message, double elapsed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Message} rejected: {Reason}")]
    private partial void LogRejected(string message, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Message} failed")]
    private partial void LogFailed(string message, Exception exception);
}
