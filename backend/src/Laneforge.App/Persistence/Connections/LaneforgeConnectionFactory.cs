using Laneforge.Common.Abstraction.Paths;
using Laneforge.Persistence;
using SQLite.Framework;
using SQLite.Framework.Enums;
using SQLite.Framework.Generated;

namespace Laneforge.App.Persistence.Connections;

[SingletonService]
internal sealed class LaneforgeConnectionFactory(ILaneforgeDirectories directories, IOptions<StoreOptions> options)
{
    private readonly SQLiteOptions _sqliteOptions = Build(directories.Database);
    private readonly int _busyTimeoutMilliseconds = (int)options.Value.BusyTimeout.TotalMilliseconds;

    public string DatabasePath { get; } = Path.GetFullPath(directories.Database);

    public LaneforgeConnection Open()
    {
        var connection = new LaneforgeConnection(_sqliteOptions);
        try
        {
            connection.Pragmas.BusyTimeout = _busyTimeoutMilliseconds;
            connection.Execute("PRAGMA synchronous = NORMAL;");
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static SQLiteOptions Build(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        return new SQLiteOptionsBuilder(Path.GetFullPath(databasePath))
            .UseWalMode()
            .UseForeignKeys()
            .UseDateTimeOffsetStorage(DateTimeOffsetStorageMode.TextFormatted, SqliteValues.TimestampFormat)
            .AddConverters()
            .UseGeneratedMaterializers()
            .DisableReflectionFallback()
            .Build();
    }
}
