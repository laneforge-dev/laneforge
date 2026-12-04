using SQLite.Framework;
using SQLite.Framework.Enums;

namespace Laneforge.Core.Store.Sqlite.Converters;

internal sealed class AgentVendorConverter : ISQLiteTypeConverter
{
    public SQLiteColumnType ColumnType => SQLiteColumnType.Text;

    public object? ToDatabase(object? value) => value is AgentVendor vendor ? StoreEnumText.From(vendor) : null;

    public object? FromDatabase(object? value) => value is string text ? StoreEnumText.ToVendor(text) : null;
}
