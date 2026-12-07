using Laneforge.Core.CostAnalysis.Budgets;

namespace Laneforge.Host.Features.Costs.Services;

[SingletonService]
internal sealed class BudgetSettingsCache
{
    public BudgetSettings Current { get; set; } = BudgetSettings.None;
}
