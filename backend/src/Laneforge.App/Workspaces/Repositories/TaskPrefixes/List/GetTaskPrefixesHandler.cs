using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes.List;

internal sealed class GetTaskPrefixesHandler(ILaneforgeStore store, IStoreSqlReader sql) : IQueryHandler<GetTaskPrefixesQuery, IReadOnlyList<RepositoryTaskPrefixContract>>
{
    private const string UsageSql =
        $"SELECT {TaskItemColumns.Prefix}, count(*), min({TaskItemColumns.Number}), max({TaskItemColumns.Number}) FROM {TaskItemTable.Name} WHERE {TaskItemColumns.RepositoryId} = @repository_id AND {TaskItemColumns.Prefix} IS NOT NULL GROUP BY {TaskItemColumns.Prefix}";

    public async ValueTask<IReadOnlyList<RepositoryTaskPrefixContract>> Handle(GetTaskPrefixesQuery query, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var prefixes = await store.RepositoryTaskPrefixes.ForRepositoryAsync(repository.Id, cancellationToken);
        var usage = new Dictionary<string, RepositoryTaskPrefixUsage>(StringComparer.Ordinal);
        foreach (var row in await sql.QueryAsync(UsageSql, [new StoreParameter("@repository_id", repository.Id)], ReadUsage, cancellationToken))
        {
            usage[row.Prefix] = row;
        }

        var result = new List<RepositoryTaskPrefixContract>(prefixes.Count);
        foreach (var prefix in prefixes)
        {
            result.Add(Mapper.Map(prefix, usage.GetValueOrDefault(prefix.Prefix)));
        }

        return result;
    }

    private static RepositoryTaskPrefixUsage ReadUsage(ref StoreRowReader row) =>
        new(row.Get<string>(0), row.Get<int>(1), row.Get<int>(2), row.Get<int>(3));
}
