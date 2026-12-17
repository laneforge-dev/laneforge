using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Workspaces.Lanes.Merged;

internal sealed class LaneMergedJob(
    IServiceScopeFactory scopes,
    JobTrigger<LaneMergeRecorder> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<LaneMergedJob> logger)
    : PeriodicJob<LaneMergeRecorder>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(5);

    protected override bool RunOnStart => false;
}
