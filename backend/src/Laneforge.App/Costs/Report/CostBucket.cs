using Laneforge.App.Costs.Persistence;

namespace Laneforge.App.Costs.Report;

internal sealed class CostBucket
{
    public double CostUsd { get; private set; }

    public double EstimatedUsd { get; private set; }

    public long Tokens { get; private set; }

    public HashSet<string> Sessions { get; } = new(StringComparer.Ordinal);

    public void Add(CostGroupRow group)
    {
        CostUsd += group.CostUsd;
        EstimatedUsd += group.EstimatedUsd;
        Tokens += group.Tokens;
        Sessions.Add(group.SessionId);
    }

    public CostBucketRow ToRow(string key, string label) => new()
    {
        Key = key,
        Label = label,
        CostUsd = CostUsd,
        EstimatedUsd = EstimatedUsd,
        Tokens = Tokens,
        Sessions = Sessions.Count
    };
}
