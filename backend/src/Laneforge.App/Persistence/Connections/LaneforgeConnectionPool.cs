namespace Laneforge.App.Persistence.Connections;

[SingletonService]
internal sealed class LaneforgeConnectionPool(LaneforgeConnectionFactory factory, IOptions<StoreOptions> options) : IDisposable
{
    private readonly Stack<LaneforgeConnection> _idle = new();
    private readonly Lock _lock = new();
    private readonly int _maxIdle = options.Value.MaxIdleConnections;
    private bool _disposed;

    public LaneforgeConnection Rent()
    {
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_idle.TryPop(out var connection))
            {
                return connection;
            }
        }

        return factory.Open();
    }

    public void Return(LaneforgeConnection connection)
    {
        lock (_lock)
        {
            if (!_disposed && _idle.Count < _maxIdle)
            {
                _idle.Push(connection);
                return;
            }
        }

        connection.Dispose();
    }

    public void Dispose()
    {
        LaneforgeConnection[] idle;
        lock (_lock)
        {
            _disposed = true;
            idle = [.. _idle];
            _idle.Clear();
        }

        foreach (var connection in idle)
        {
            connection.Dispose();
        }
    }
}
