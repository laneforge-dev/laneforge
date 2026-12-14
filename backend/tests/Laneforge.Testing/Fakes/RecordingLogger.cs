using Microsoft.Extensions.Logging;

namespace Laneforge.Testing.Fakes;

public sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<Exception?> _exceptions = [];
    private readonly List<LogLevel> _levels = [];

    public IReadOnlyList<Exception?> Exceptions => _exceptions;

    public IReadOnlyList<LogLevel> Levels
    {
        get
        {
            lock (_levels)
            {
                return [.. _levels];
            }
        }
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        lock (_levels)
        {
            _levels.Add(logLevel);
            _exceptions.Add(exception);
        }
    }
}
