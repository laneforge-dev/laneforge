namespace Laneforge.Core.Store.Sqlite;

[SingletonService]
internal sealed class DatabaseInitializer(LaneforgeConnectionPool pool)
{
    private readonly Lock _lock = new();
    private bool _initialized;

    public void Initialize()
    {
        lock (_lock)
        {
            if (_initialized)
            {
                return;
            }

            var connection = pool.Rent();
            try
            {
                LaneforgeSchema.Apply(connection);
            }
            catch
            {
                connection.Dispose();
                throw;
            }

            pool.Return(connection);
            _initialized = true;
        }
    }
}
