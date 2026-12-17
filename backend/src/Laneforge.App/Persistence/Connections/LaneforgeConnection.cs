using Laneforge.Persistence;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Connections;

internal sealed class LaneforgeConnection(SQLiteOptions options) : SQLiteDatabase(options)
{
    protected override void OnModelCreating(SQLiteModelBuilder builder) => StoreMapping.Configure(builder);

    public void SetDurable(bool durable) =>
        Execute(durable ? "PRAGMA synchronous = FULL;" : "PRAGMA synchronous = NORMAL;");

    public ImmediateTransaction BeginImmediate() => new(this);

    public IReadOnlyList<string> ReadStrings(string sql, params SQLiteParameter[] parameters)
    {
        var values = new List<string>();
        using var reader = CreateCommand(sql, [.. parameters]).ExecuteReader();
        while (reader.Read())
        {
            values.Add(reader.GetString(0)!);
        }

        return values;
    }

    public long ReadInt64(string sql, params SQLiteParameter[] parameters)
    {
        using var reader = CreateCommand(sql, [.. parameters]).ExecuteReader();
        return reader.Read() ? reader.GetInt64(0) : 0;
    }
}
