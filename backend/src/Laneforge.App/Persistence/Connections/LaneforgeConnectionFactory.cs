using System.Globalization;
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
    private readonly string[] _pragmas =
    [
        "PRAGMA synchronous = NORMAL;",
        string.Create(CultureInfo.InvariantCulture, $"PRAGMA cache_size = -{options.Value.CacheSizeKibibytes};"),
        "PRAGMA temp_store = MEMORY;",
        string.Create(CultureInfo.InvariantCulture, $"PRAGMA mmap_size = {options.Value.MmapSizeBytes};"),
        string.Create(CultureInfo.InvariantCulture, $"PRAGMA journal_size_limit = {options.Value.JournalSizeLimitBytes};")
    ];

    public string DatabasePath { get; } = Path.GetFullPath(directories.Database);

    public LaneforgeConnection Open()
    {
        var connection = new LaneforgeConnection(_sqliteOptions);
        try
        {
            connection.Pragmas.BusyTimeout = _busyTimeoutMilliseconds;
            for (var index = 0; index < _pragmas.Length; index++)
            {
                connection.Execute(_pragmas[index]);
            }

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
