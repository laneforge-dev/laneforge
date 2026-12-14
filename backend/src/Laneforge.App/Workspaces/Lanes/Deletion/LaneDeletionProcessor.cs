using Laneforge.App.Abstraction.Jobs;

namespace Laneforge.App.Workspaces.Lanes.Deletion;

internal sealed class LaneDeletionProcessor : IJobService
{
    public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
