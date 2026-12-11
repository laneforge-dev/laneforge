using Laneforge.Core.Store.Options;
using Laneforge.Core.Store.Sqlite.Converters;
using SQLite.Framework;
using SQLite.Framework.Enums;
using SQLite.Framework.Generated;

namespace Laneforge.Core.Store.Sqlite;

[SingletonService]
internal sealed class LaneforgeDatabaseOptions(IOptions<StoreOptions> options)
{
    public SQLiteOptions Value { get; } = Build(options.Value);

    private static SQLiteOptions Build(StoreOptions options)
    {
        var databasePath = Path.GetFullPath(options.DatabasePath);
        var directory = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        return new SQLiteOptionsBuilder(databasePath)
            .UseWalMode()
            .UseForeignKeys()
            .UseDateTimeOffsetStorage(DateTimeOffsetStorageMode.TextFormatted, SqliteValues.TimestampFormat)
            .AddTypeConverter<AgentSessionKind>(new AgentSessionKindConverter())
            .AddTypeConverter<AgentVendor>(new AgentVendorConverter())
            .AddTypeConverter<AgentSessionStatus>(new AgentSessionStatusConverter())
            .AddTypeConverter<LiveMessageState>(new LiveMessageStateConverter())
            .UseGeneratedMaterializers()
            .DisableReflectionFallback()
            .Build();
    }
}
