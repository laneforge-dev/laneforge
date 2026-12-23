using Laneforge.App.Abstraction.Events;
using Laneforge.App.Workspaces.LaneGit.PullRequests;
using Laneforge.App.Workspaces.Lanes.Merged;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class LaneEventRecorder(LaneEventLog log) : IEventHandler<LaneMerged>, IEventHandler<PullRequestOpened>
{
    public ValueTask HandleAsync(LaneMerged @event, CancellationToken cancellationToken)
    {
        log.Raised.Enqueue(@event);
        return ValueTask.CompletedTask;
    }

    public ValueTask HandleAsync(PullRequestOpened @event, CancellationToken cancellationToken)
    {
        log.Raised.Enqueue(@event);
        return ValueTask.CompletedTask;
    }
}
