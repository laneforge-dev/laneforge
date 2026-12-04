using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.Abstraction.CostAnalysis;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface ICostInsightRule
{
    IEnumerable<CostInsight> Evaluate(CostInsightContext context);
}
