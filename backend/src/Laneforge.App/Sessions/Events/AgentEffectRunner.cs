using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Jobs;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes.Deletions;
using Laneforge.App.Workspaces.Radar;

namespace Laneforge.App.Sessions.Events;

[ScopedService]
internal sealed class AgentEffectRunner(
    RadarSignals radar,
    UsageLimitsState usageLimits,
    JobTrigger<UsageLimitsRefresher> usageLimitsRefresh,
    JobTrigger<LaneDeletionProcessor> laneDeletions)
{
    public void Run(LiveSession? live, AppliedEffects effects)
    {
        if (effects.UsageLimits is { } reading)
        {
            usageLimits.Report(effects.AgentId, reading);
            usageLimitsRefresh.Request();
        }

        if (effects.FileChanged)
        {
            radar.Bump(effects.LaneId);
        }

        if (effects.TurnEnded)
        {
            radar.Request(effects.RepositoryId);
        }

        if (effects.LaneDeletionId is not null && (effects.TurnEnded || live is null))
        {
            laneDeletions.Request();
        }
    }
}
