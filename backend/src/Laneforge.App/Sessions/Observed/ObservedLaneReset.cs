using Laneforge.App.Abstraction.Events;
using Laneforge.App.Workspaces.Lanes;

namespace Laneforge.App.Sessions.Observed;

internal sealed class ObservedLaneReset(ObservedLaneResolver lanes) : IEventHandler<LanesChanged>
{
    public ValueTask HandleAsync(LanesChanged changed, CancellationToken cancellationToken)
    {
        lanes.Forget();
        return ValueTask.CompletedTask;
    }
}
