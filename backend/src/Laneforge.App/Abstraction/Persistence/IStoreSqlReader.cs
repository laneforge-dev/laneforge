using Laneforge.App.Persistence;

namespace Laneforge.App.Abstraction.Persistence;

internal interface IStoreSqlReader
{
    Task<IReadOnlyList<T>> QueryAsync<T>(string sql, IReadOnlyList<StoreParameter> parameters, StoreRowMapper<T> map, CancellationToken cancellationToken);
}
