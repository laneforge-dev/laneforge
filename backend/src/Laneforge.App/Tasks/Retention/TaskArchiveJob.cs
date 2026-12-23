using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Tasks.Retention;

internal sealed class TaskArchiveJob(
    IServiceScopeFactory scopes,
    JobTrigger<TaskArchiver> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<TaskArchiveJob> logger)
    : PeriodicJob<TaskArchiver>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => TaskRetention.Interval;
}
