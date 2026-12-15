using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

internal sealed class LaneDeletionJob(
    IServiceScopeFactory scopes,
    JobTrigger<LaneDeletionProcessor> trigger,
    AppStartupGate gate,
    TimeProvider time,
    IOptions<LaneDeletionOptions> options,
    ILogger<LaneDeletionJob> logger)
    : PeriodicJob<LaneDeletionProcessor>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => options.Value.CheckInterval;
}
