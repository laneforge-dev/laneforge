using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Laneforge.Core.Store.Sqlite.Converters;

internal sealed class AgentSessionKindConverter : ISQLiteTypeConverter
{
    public SQLiteColumnType ColumnType => SQLiteColumnType.Text;

    public object? ToDatabase(object? value) => value is AgentSessionKind kind ? StoreEnumText.From(kind) : null;

    public object? FromDatabase(object? value) => value is string text ? StoreEnumText.ToKind(text) : null;
}
