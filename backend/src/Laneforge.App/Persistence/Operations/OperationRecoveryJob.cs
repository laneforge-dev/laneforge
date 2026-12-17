using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Persistence.Operations;

internal sealed class OperationRecoveryJob(
    IServiceScopeFactory scopes,
    JobTrigger<OperationRecovery> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<OperationRecoveryJob> logger)
    : PeriodicJob<OperationRecovery>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(5);

    protected override bool RunOnStart => false;
}
