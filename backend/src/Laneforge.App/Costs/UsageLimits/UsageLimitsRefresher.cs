using Laneforge.App.Abstraction.Jobs;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed class UsageLimitsRefresher : IJobService
{
    public Task RunAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
