using Laneforge.Contracts.Features.Costs.Models;
using Laneforge.Core.CostAnalysis.Budgets;
using Laneforge.Host.Features.Costs.Extensions;
using Laneforge.Host.Features.Costs.Services;

namespace Laneforge.Host.Features.Costs.Endpoints.UpdateBudgets;

internal sealed class UpdateBudgetsCommandHandler(BudgetSettingsService budgets)
    : ICommandHandler<UpdateBudgetsCommand, BudgetSettingsContract>
{
    public async ValueTask<BudgetSettingsContract> Handle(UpdateBudgetsCommand command, CancellationToken cancellationToken)
    {
        var current = budgets.Current;
        return (await budgets.UpdateAsync(
            new BudgetSettings(
                command.DailyUsd,
                command.WeeklyUsd,
                command.MonthlyUsd,
                command.PerAgentUsd,
                command.WarnAtPercent ?? current.WarnAtPercent,
                command.AtLimit switch
                {
                    BudgetLimitActionContract.BlockNewAgents => BudgetLimitAction.BlockNewAgents,
                    BudgetLimitActionContract.WarnOnly => BudgetLimitAction.WarnOnly,
                    _ => current.AtLimit
                }),
            cancellationToken)).ToContract();
    }
}
