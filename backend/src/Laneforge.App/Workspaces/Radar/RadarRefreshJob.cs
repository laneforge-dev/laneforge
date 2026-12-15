using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Workspaces.Radar;

internal sealed class RadarRefreshJob(
    IServiceScopeFactory scopes,
    JobTrigger<RadarRefresher> trigger,
    AppStartupGate gate,
    TimeProvider time,
    IOptions<RadarOptions> options,
    ILogger<RadarRefreshJob> logger)
    : PeriodicJob<RadarRefresher>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => options.Value.FallbackInterval;

    protected override bool RunOnStart => false;
}
