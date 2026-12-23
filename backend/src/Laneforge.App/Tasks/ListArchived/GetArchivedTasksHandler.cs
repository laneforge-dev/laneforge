using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Responses;
using Mediator;

namespace Laneforge.App.Tasks.ListArchived;

internal sealed class GetArchivedTasksHandler(ILaneforgeStore store, IStoreSqlReader sql, TaskViews views) : IQueryHandler<GetArchivedTasksQuery, TaskPageResponse>
{
    public async ValueTask<TaskPageResponse> Handle(GetArchivedTasksQuery query, CancellationToken cancellationToken)
    {
        TaskListCursor? after = TaskListCursor.TryParse(query.Cursor, out var cursor) ? cursor : null;
        var page = await store.Tasks.PageAsync(sql, TaskPageKind.Archived, query.RepositoryId, after, query.Take, cancellationToken);
        return new TaskPageResponse(await views.ToContractsAsync(page.Tasks, cancellationToken), page.Next?.Format());
    }
}
