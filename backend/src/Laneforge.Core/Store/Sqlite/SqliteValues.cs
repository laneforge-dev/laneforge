using System.Globalization;

namespace Laneforge.Core.Store.Sqlite;

internal static class SqliteValues
{
    public const string TimestampFormat = "O";

    public static string FromGuid(Guid value) => value.ToString("D", CultureInfo.InvariantCulture);

    public static DateTimeOffset ToStored(DateTimeOffset value) => value.ToUniversalTime();

    public static string FromTimestamp(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(TimestampFormat, CultureInfo.InvariantCulture);
}
