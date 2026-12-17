using Laneforge.App.Jobs;
using Laneforge.App.Startup;

namespace Laneforge.App.Attachments.Sweep;

internal sealed class AttachmentSweepJob(
    IServiceScopeFactory scopes,
    JobTrigger<AttachmentSweeper> trigger,
    AppStartupGate gate,
    TimeProvider time,
    ILogger<AttachmentSweepJob> logger)
    : PeriodicJob<AttachmentSweeper>(scopes, trigger, gate, time, logger)
{
    protected override TimeSpan Interval => AttachmentSweeper.Interval;
}
