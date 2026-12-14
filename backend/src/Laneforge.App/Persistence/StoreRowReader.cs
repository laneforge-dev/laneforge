using System.Runtime.CompilerServices;
using Laneforge.App.Persistence.Connections;
using SQLite.Framework;

namespace Laneforge.App.Persistence;

internal ref struct StoreRowReader(SQLiteDataReader reader)
{
    public T Get<T>(int ordinal)
    {
        if (typeof(T) == typeof(long))
        {
            var value = reader.GetInt64(ordinal);
            return Unsafe.As<long, T>(ref value);
        }

        if (typeof(T) == typeof(int))
        {
            var value = reader.GetInt32(ordinal);
            return Unsafe.As<int, T>(ref value);
        }

        if (typeof(T) == typeof(double))
        {
            var value = reader.GetDouble(ordinal);
            return Unsafe.As<double, T>(ref value);
        }

        if (typeof(T) == typeof(bool))
        {
            var value = reader.GetInt64(ordinal) != 0;
            return Unsafe.As<bool, T>(ref value);
        }

        if (typeof(T) == typeof(Guid))
        {
            var value = Guid.Parse(reader.GetString(ordinal)!);
            return Unsafe.As<Guid, T>(ref value);
        }

        if (typeof(T) == typeof(DateTimeOffset))
        {
            var value = SqliteValues.ToTimestamp(reader.GetString(ordinal)!);
            return Unsafe.As<DateTimeOffset, T>(ref value);
        }

        if (typeof(T) == typeof(string))
        {
            return (T)(object)reader.GetString(ordinal)!;
        }

        throw new NotSupportedException($"Column type {typeof(T).Name} is not supported.");
    }

    public T? GetNullable<T>(int ordinal)
        where T : struct =>
        reader.IsDBNull(ordinal) ? null : Get<T>(ordinal);

    public string? GetString(int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
}
