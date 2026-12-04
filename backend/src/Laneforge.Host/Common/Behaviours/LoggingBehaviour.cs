using System.Diagnostics;
using Laneforge.Core.Abstraction.Common;

namespace Laneforge.Host.Common.Behaviours;

internal sealed partial class LoggingBehaviour<TMessage, TResponse>(
    ILogger<LoggingBehaviour<TMessage, TResponse>> logger) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private static readonly string MessageName = typeof(TMessage).Name;

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var response = await next(message, cancellationToken);
            LogSuccess(MessageName, stopwatch.Elapsed.TotalMilliseconds);
            return response;
        }
        catch (Exception exception) when (exception is ILaneforgeException or ValidationException)
        {
            LogRejected(MessageName, exception.Message);
            throw;
        }
        catch (Exception exception)
        {
            LogException(MessageName, exception);
            throw;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Executed {Type} handler in {Elapsed} ms")]
    private partial void LogSuccess(string type, double elapsed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Type} handler rejected the request: {Reason}")]
    private partial void LogRejected(string type, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Exception during {Type} handler")]
    private partial void LogException(string type, Exception exception);
}
