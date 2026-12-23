using Laneforge.App.Abstraction.Events;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Lanes.Merged;

namespace Laneforge.App.Tasks.Workflow;

internal sealed class LaneMergedWorkflow(TaskWorkflow workflow) : IEventHandler<LaneMerged>
{
    public async ValueTask HandleAsync(LaneMerged merged, CancellationToken cancellationToken) =>
        await workflow.AdvanceLaneTaskAsync(merged.LaneId, TaskItemStatus.Done, cancellationToken);
}
