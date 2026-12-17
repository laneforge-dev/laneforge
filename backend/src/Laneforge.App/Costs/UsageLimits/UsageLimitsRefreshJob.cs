using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed class UsageLimitsRefreshJob(
    IServiceScopeFactory scopes,
    JobTrigger<UsageLimitsRefresher> trigger,
    AppStartupGate gate,
    IOptions<UsageLimitsOptions> options,
    TimeProvider time,
    ILogger<UsageLimitsRefreshJob> logger)
    : PeriodicJob<UsageLimitsRefresher>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval { get; } = options.Value.CheckInterval;
}
