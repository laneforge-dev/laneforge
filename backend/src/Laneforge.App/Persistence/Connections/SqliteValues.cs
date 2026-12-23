using System.Globalization;

namespace Laneforge.App.Persistence.Connections;

internal static class SqliteValues
{
    public const string TimestampFormat = "O";

    public static string FromGuid(Guid value) => value.ToString("D", CultureInfo.InvariantCulture);

    public static string FromTimestamp(DateTimeOffset value) =>
        value.ToUniversalTime().ToString(TimestampFormat, CultureInfo.InvariantCulture);

    public static DateTimeOffset ToTimestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();

    public static object? ToParameter(object? value) => value switch
    {
        Guid guid => FromGuid(guid),
        DateTimeOffset timestamp => FromTimestamp(timestamp),
        bool flag => flag ? 1L : 0L,
        _ => value
    };
}
