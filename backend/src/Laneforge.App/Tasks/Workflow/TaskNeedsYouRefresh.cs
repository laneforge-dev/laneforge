using Laneforge.App.Abstraction.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Events;

namespace Laneforge.App.Tasks.Workflow;

internal sealed class TaskNeedsYouRefresh(ILaneforgeStore store, TaskViews views, IClientEventPublisher events) : IEventHandler<LanePendingInputsChanged>
{
    public async ValueTask HandleAsync(LanePendingInputsChanged changed, CancellationToken cancellationToken)
    {
        foreach (var task in await store.LinkedToLaneAsync(changed.LaneId, cancellationToken))
        {
            if (task.ArchivedAt is null)
            {
                events.Publish(new TaskUpdated(await views.ToContractAsync(task, cancellationToken)));
            }
        }
    }
}
