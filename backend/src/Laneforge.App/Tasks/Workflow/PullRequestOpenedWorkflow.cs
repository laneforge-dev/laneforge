using Laneforge.App.Abstraction.Events;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.LaneGit.PullRequests;

namespace Laneforge.App.Tasks.Workflow;

internal sealed class PullRequestOpenedWorkflow(TaskWorkflow workflow) : IEventHandler<PullRequestOpened>
{
    public async ValueTask HandleAsync(PullRequestOpened opened, CancellationToken cancellationToken) =>
        await workflow.AdvanceLaneTaskAsync(opened.LaneId, TaskItemStatus.Review, cancellationToken);
}
