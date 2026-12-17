using Laneforge.App.Costs.Insights;

namespace Laneforge.App.Abstraction.Costs;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface ICostInsightRule
{
    IEnumerable<CostInsight> Evaluate(CostInsightContext context);
}
