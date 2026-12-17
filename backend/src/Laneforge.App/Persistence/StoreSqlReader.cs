using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Errors;
using SQLite.Framework;
using SQLite.Framework.Exceptions;

namespace Laneforge.App.Persistence;

[ScopedService(typeof(IStoreSqlReader))]
internal sealed class StoreSqlReader(LaneforgeConnectionPool pool) : IStoreSqlReader
{
    public Task<IReadOnlyList<T>> QueryAsync<T>(string sql, IReadOnlyList<StoreParameter> parameters, StoreRowMapper<T> map, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sqliteParameters = new List<SQLiteParameter>(parameters.Count);
        for (var i = 0; i < parameters.Count; i++)
        {
            sqliteParameters.Add(new SQLiteParameter { Name = parameters[i].Name, Value = SqliteValues.ToParameter(parameters[i].Value) });
        }

        var connection = pool.Rent();
        try
        {
            var rows = new List<T>();
            using var reader = connection.CreateCommand(sql, sqliteParameters).ExecuteReader();
            while (reader.Read())
            {
                var row = new StoreRowReader(reader);
                rows.Add(map(ref row));
            }

            return Task.FromResult<IReadOnlyList<T>>(rows);
        }
        catch (SQLiteException exception)
        {
            throw StoreErrors.Translate(exception);
        }
        finally
        {
            pool.Return(connection);
        }
    }
}
