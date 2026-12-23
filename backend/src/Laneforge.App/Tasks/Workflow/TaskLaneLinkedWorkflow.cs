using Laneforge.App.Abstraction.Events;
using Laneforge.App.Tasks.Lanes;
using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Workflow;

internal sealed class TaskLaneLinkedWorkflow(TaskWorkflow workflow) : IEventHandler<TaskLaneLinked>
{
    public async ValueTask HandleAsync(TaskLaneLinked linked, CancellationToken cancellationToken) =>
        await workflow.AdvanceAsync(linked.TaskId, TaskItemStatus.InProgress, cancellationToken);
}
