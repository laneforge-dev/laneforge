using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Sessions.PendingInputs.Prune;

internal sealed class PruneResolvedPendingInputsJob(
    IServiceScopeFactory scopes,
    JobTrigger<PruneResolvedPendingInputs> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<PruneResolvedPendingInputsJob> logger)
    : PeriodicJob<PruneResolvedPendingInputs>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => PendingInputPruneOptions.Interval;
}
