using Microsoft.Extensions.Logging;

namespace Laneforge.Core.UnitTests.Fakes;

internal sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<Exception?> _exceptions = [];

    public IReadOnlyList<Exception?> Exceptions => _exceptions;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _exceptions.Add(exception);
}
