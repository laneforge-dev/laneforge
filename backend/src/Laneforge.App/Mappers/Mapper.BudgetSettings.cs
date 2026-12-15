using Laneforge.App.Costs.Budgets.Models;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static BudgetSettingsContract Map(BudgetSettings settings) =>
        new(
            settings.DailyUsd,
            settings.DailyAtLimit,
            settings.WeeklyUsd,
            settings.WeeklyAtLimit,
            settings.MonthlyUsd,
            settings.MonthlyAtLimit,
            settings.PerAgentUsd,
            settings.PerAgentAtLimit,
            settings.WarnAtPercent);
}
