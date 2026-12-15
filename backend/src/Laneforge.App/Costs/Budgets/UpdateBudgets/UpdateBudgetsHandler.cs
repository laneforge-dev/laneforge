using Laneforge.App.Costs.Budgets.Models;
using Laneforge.App.Costs.Mapping;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Costs.Models;
using Mediator;

namespace Laneforge.App.Costs.Budgets.UpdateBudgets;

internal sealed class UpdateBudgetsHandler(ISettings<BudgetSettings> settings)
    : ICommandHandler<UpdateBudgetsCommand, BudgetSettingsContract>
{
    public async ValueTask<BudgetSettingsContract> Handle(UpdateBudgetsCommand command, CancellationToken cancellationToken)
    {
        var current = settings.Current;
        var updated = current with
        {
            DailyUsd = command.DailyUsd,
            DailyAtLimit = command.DailyAtLimit ?? current.DailyAtLimit,
            WeeklyUsd = command.WeeklyUsd,
            WeeklyAtLimit = command.WeeklyAtLimit ?? current.WeeklyAtLimit,
            MonthlyUsd = command.MonthlyUsd,
            MonthlyAtLimit = command.MonthlyAtLimit ?? current.MonthlyAtLimit,
            PerAgentUsd = command.PerAgentUsd,
            PerAgentAtLimit = command.PerAgentAtLimit ?? current.PerAgentAtLimit,
            WarnAtPercent = command.WarnAtPercent ?? current.WarnAtPercent
        };
        if (updated != current)
        {
            await settings.SaveAsync(updated, cancellationToken);
        }

        return CostMapper.ToContract(updated);
    }
}
