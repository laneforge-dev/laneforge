using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Laneforge.Core.Store.Sqlite.Converters;

internal sealed class LiveMessageStateConverter : ISQLiteTypeConverter
{
    public SQLiteColumnType ColumnType => SQLiteColumnType.Text;

    public object? ToDatabase(object? value) => value is LiveMessageState state ? StoreEnumText.From(state) : null;

    public object? FromDatabase(object? value) => value is string text ? StoreEnumText.ToLiveMessageState(text) : null;
}
