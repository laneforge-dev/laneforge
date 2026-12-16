using Laneforge.App.Jobs;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Startup;

namespace Laneforge.App.Persistence.Maintenance;

internal sealed class StoreOptimizeJob(
    IServiceScopeFactory scopes,
    JobTrigger<StoreOptimizer> trigger,
    AppStartupGate gate,
    IOptions<StoreOptions> options,
    TimeProvider time,
    ILogger<StoreOptimizeJob> logger)
    : PeriodicJob<StoreOptimizer>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval { get; } = options.Value.OptimizeInterval;
}
