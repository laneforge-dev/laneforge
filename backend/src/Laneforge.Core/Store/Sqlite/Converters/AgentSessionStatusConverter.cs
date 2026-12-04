using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Laneforge.Core.Store.Sqlite.Converters;

internal sealed class AgentSessionStatusConverter : ISQLiteTypeConverter
{
    public SQLiteColumnType ColumnType => SQLiteColumnType.Text;

    public object? ToDatabase(object? value) => value is AgentSessionStatus status ? StoreEnumText.From(status) : null;

    public object? FromDatabase(object? value) => value is string text ? StoreEnumText.ToStatus(text) : null;
}
