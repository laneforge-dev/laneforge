using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.List;

internal sealed class GetTasksHandler(ILaneforgeStore store, TaskViews views) : IQueryHandler<GetTasksQuery, IReadOnlyList<TaskContract>>
{
    public async ValueTask<IReadOnlyList<TaskContract>> Handle(GetTasksQuery query, CancellationToken cancellationToken)
    {
        if (query.RepositoryId is { } repositoryId)
        {
            await store.Repositories.GetAsync(repositoryId, cancellationToken);
        }

        var active = new HashSet<Guid>(await store.Repositories.AllIdsAsync(cancellationToken));
        var rows = await store.Tasks.ActiveAsync(query.RepositoryId, cancellationToken);
        var tasks = new List<TaskItemRecord>(rows.Count);
        foreach (var row in rows)
        {
            if (active.Contains(row.RepositoryId))
            {
                tasks.Add(row);
            }
        }

        tasks.Sort(static (left, right) =>
        {
            var byRank = string.CompareOrdinal(left.Rank, right.Rank);
            return byRank != 0 ? byRank : left.Id.CompareTo(right.Id);
        });
        return await views.ToContractsAsync(tasks, cancellationToken);
    }
}
