namespace Laneforge.App.Persistence.Connections;

internal sealed class ImmediateTransaction : IDisposable
{
    private readonly LaneforgeConnection _connection;
    private bool _completed;

    public ImmediateTransaction(LaneforgeConnection connection)
    {
        _connection = connection;
        _connection.Execute("BEGIN IMMEDIATE;");
    }

    public void Commit()
    {
        _connection.Execute("COMMIT;");
        _completed = true;
    }

    public void Dispose()
    {
        if (_completed)
        {
            return;
        }

        _completed = true;
        _connection.Execute("ROLLBACK;");
    }
}
