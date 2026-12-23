using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Tasks.Labels;

[ScopedService]
internal sealed class TaskLabelChanges(ILaneforgeStore store, TaskViews views, IClientEventPublisher events)
{
    public async Task PublishAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        if (taskIds.Count == 0)
        {
            return;
        }

        var rows = await store.Tasks.ByIdsAsync(taskIds, cancellationToken);
        var active = new List<TaskItemRecord>(rows.Count);
        foreach (var row in rows)
        {
            if (row is { ArchivedAt: null, DeletedAt: null })
            {
                active.Add(row);
            }
        }

        foreach (var contract in await views.ToContractsAsync(active, cancellationToken))
        {
            events.Publish(new TaskUpdated(contract));
        }
    }
}
