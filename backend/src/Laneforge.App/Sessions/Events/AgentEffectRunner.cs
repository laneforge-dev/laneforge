using Laneforge.App.Abstraction.Costs;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Costs.Budgets;
using Laneforge.App.Costs.UsageLimits;
using Laneforge.App.Jobs;
using Laneforge.App.Sessions.Mapping;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes.Deletions;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Sessions.Events;

[ScopedService]
internal sealed class AgentEffectRunner(
    IBudgetGuard budget,
    IClientEventPublisher events,
    LiveSessions liveSessions,
    RadarSignals radar,
    UsageLimitsState usageLimits,
    JobTrigger<UsageLimitsRefresher> usageLimitsRefresh,
    JobTrigger<LaneDeletionProcessor> laneDeletions,
    SessionStarter starter)
{
    public async Task RunAsync(LiveSession? live, AppliedEffects effects, CancellationToken cancellationToken)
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

        if (effects.Spend is { } spend)
        {
            foreach (var crossing in budget.Record(spend))
            {
                if (crossing.Crossed)
                {
                    events.Publish(BudgetReachedMapping.From(crossing));
                }

                if (crossing is { AtLimit: BudgetLimitActionContract.Stop, State: BudgetStateContract.Over })
                {
                    await StopForBudgetAsync(crossing, cancellationToken);
                }
            }
        }
    }

    private async Task StopForBudgetAsync(BudgetCrossing crossing, CancellationToken cancellationToken)
    {
        if (crossing.Period is null)
        {
            if (liveSessions.Find(crossing.SessionId) is { } live)
            {
                await starter.StopForBudgetAsync(live, crossing, cancellationToken);
            }

            return;
        }

        foreach (var live in liveSessions.All())
        {
            await starter.StopForBudgetAsync(live, crossing, cancellationToken);
        }
    }
}
