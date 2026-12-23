using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Tasks.Retention;

internal sealed class TaskTrashPurgeJob(
    IServiceScopeFactory scopes,
    JobTrigger<TaskTrashPurger> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<TaskTrashPurgeJob> logger)
    : PeriodicJob<TaskTrashPurger>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => TaskRetention.Interval;
}
