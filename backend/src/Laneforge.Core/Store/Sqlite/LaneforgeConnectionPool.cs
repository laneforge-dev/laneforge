namespace Laneforge.Core.Store.Sqlite;

[SingletonService]
internal sealed class LaneforgeConnectionPool(LaneforgeDatabaseOptions options) : IDisposable
{
    private const int MaxIdleConnections = 4;

    private readonly Stack<LaneforgeConnection> _idle = new();
    private readonly Lock _lock = new();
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

        return new LaneforgeConnection(options);
    }

    public void Return(LaneforgeConnection connection)
    {
        lock (_lock)
        {
            if (!_disposed && _idle.Count < MaxIdleConnections)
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
