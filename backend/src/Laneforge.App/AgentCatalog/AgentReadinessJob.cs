using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.AgentCatalog;

internal sealed class AgentReadinessJob(
    IServiceScopeFactory scopes,
    JobTrigger<AgentReadinessRefresher> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<AgentReadinessJob> logger)
    : PeriodicJob<AgentReadinessRefresher>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => Timeout.InfiniteTimeSpan;
}
