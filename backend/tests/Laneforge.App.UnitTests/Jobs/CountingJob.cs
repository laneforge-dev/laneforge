using Laneforge.App.Jobs;
using Laneforge.App.Startup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Laneforge.App.UnitTests.Jobs;

internal sealed class CountingJob(
    IServiceScopeFactory scopes,
    JobTrigger<CountingJobService> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<CountingJob> logger)
    : PeriodicJob<CountingJobService>(scopes, trigger, gate, time, logger)
{
    public static readonly TimeSpan Every = TimeSpan.FromMinutes(5);

    protected override TimeSpan Interval => Every;
}
