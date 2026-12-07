namespace Laneforge.Core.Store.Sqlite;

[SingletonService]
internal sealed class DatabaseInitializer(LaneforgeDatabaseOptions options)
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

            using var database = new LaneforgeDatabase(options);
            LaneforgeSchema.Apply(database);
            _initialized = true;
        }
    }
}
