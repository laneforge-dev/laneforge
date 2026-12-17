using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Jobs;
using Laneforge.App.Startup;
using Laneforge.App.Workspaces.Lanes.Deletions;
using Laneforge.App.Workspaces.Lanes.Publishing;

namespace Laneforge.App.Workspaces.Lanes;

internal sealed class LaneRecovery(
    LanePublisher publisher,
    JobTrigger<LaneDeletionProcessor> deletions) : IStartupRecovery
{
    public StartupRecoveryStage Stage => StartupRecoveryStage.Workspaces;

    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        await publisher.RunAsync(cancellationToken);
        deletions.Request();
    }
}
