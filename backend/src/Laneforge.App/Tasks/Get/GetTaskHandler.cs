using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Get;

internal sealed class GetTaskHandler(ILaneforgeStore store, TaskViews views) : IQueryHandler<GetTaskQuery, TaskContract>
{
    public async ValueTask<TaskContract> Handle(GetTaskQuery query, CancellationToken cancellationToken) =>
        await views.ToContractAsync(await store.Tasks.GetAsync(query.TaskId, cancellationToken), cancellationToken);
}
