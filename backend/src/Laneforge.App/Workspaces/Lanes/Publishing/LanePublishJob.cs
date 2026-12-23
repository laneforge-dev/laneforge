using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Workspaces.Lanes.Publishing;

internal sealed class LanePublishJob(
    IServiceScopeFactory scopes,
    JobTrigger<LanePublisher> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<LanePublishJob> logger)
    : PeriodicJob<LanePublisher>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);
}
