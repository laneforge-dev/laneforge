using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Tasks.Persistence;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Tasks.Models;
using Mediator;

namespace Laneforge.App.Tasks.Labels.List;

internal sealed class GetTaskLabelsHandler(ILaneforgeStore store) : IQueryHandler<GetTaskLabelsQuery, IReadOnlyList<TaskLabelContract>>
{
    public async ValueTask<IReadOnlyList<TaskLabelContract>> Handle(GetTaskLabelsQuery query, CancellationToken cancellationToken)
    {
        await store.Repositories.GetAsync(query.RepositoryId, cancellationToken);
        var labels = await store.TaskLabels.ForRepositoryAsync(query.RepositoryId, cancellationToken);
        var result = new TaskLabelContract[labels.Count];
        for (var index = 0; index < labels.Count; index++)
        {
            result[index] = Mapper.Map(labels[index]);
        }

        return result;
    }
}
