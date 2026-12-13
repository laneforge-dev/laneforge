using Laneforge.Persistence;
using SQLite.Framework;

namespace Laneforge.Core.Store.Sqlite;

internal sealed class LaneforgeConnection : SQLiteDatabase
{
    private const int BusyTimeoutMilliseconds = 30_000;

    public LaneforgeConnection(LaneforgeDatabaseOptions options)
        : base(options.Value)
    {
        try
        {
            Pragmas.BusyTimeout = BusyTimeoutMilliseconds;
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    protected override void OnModelCreating(SQLiteModelBuilder builder) => StoreMapping.Configure(builder);
}
