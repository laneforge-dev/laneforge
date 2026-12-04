namespace Laneforge.Core.CostAnalysis.Models;

internal sealed record CostSessionInput(
    AgentSession Session,
    IReadOnlyList<CostRecord> Records,
    IReadOnlyList<AgentEvent> Activity)
{
    public double CostUsd => Records.Sum(record => record.CostUsd ?? 0);

    public double EstimatedUsd => Records.Where(record => record.Estimated).Sum(record => record.CostUsd ?? 0);
}
