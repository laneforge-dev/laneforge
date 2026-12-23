using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Sessions.Observed;

internal sealed class ObservedIngestionJob(
    IServiceScopeFactory scopes,
    JobTrigger<ObservedIngestion> trigger,
    AppStartupGate gate,
    TimeProvider time,
    IOptions<ObservedOptions> options,
    ILogger<ObservedIngestionJob> logger) : PeriodicJob<ObservedIngestion>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => options.Value.ScanInterval;
}
