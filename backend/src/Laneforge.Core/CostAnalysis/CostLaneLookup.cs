using Laneforge.Core.CostAnalysis.Models;

namespace Laneforge.Core.CostAnalysis;

internal sealed class CostLaneLookup
{
    private const string NoLaneLabel = "No lane";
    private static readonly CostLaneReference NoLane = new(CostAggregator.NoKey, NoLaneLabel, null, null, null);

    private readonly Dictionary<Guid, CostLaneReference> _byId;
    private readonly Dictionary<(Guid RepositoryId, string Branch), CostLaneReference> _byBranch;

    public CostLaneLookup(IEnumerable<StoredLane> lanes)
    {
        _byId = lanes.ToDictionary(lane => lane.Id, lane => new CostLaneReference(
            lane.Id.ToString(), lane.Name, lane.RepositoryId, lane.Branch, lane));
        _byBranch = _byId.Values
            .GroupBy(reference => (reference.StoredLane!.RepositoryId, reference.StoredLane.Branch))
            .ToDictionary(group => group.Key, group => group.First());
    }

    public CostLaneReference Resolve(AgentSession session, CostRecord record)
    {
        if (record is { RepositoryId: { } repositoryId, Branch: { Length: > 0 } branch })
        {
            return _byBranch.TryGetValue((repositoryId, branch), out var lane)
                ? lane
                : new CostLaneReference($"{repositoryId}:{branch}", branch, repositoryId, branch, null);
        }

        return session.LaneId is { } laneId
            ? _byId.GetValueOrDefault(laneId) ?? NoLane with { Key = laneId.ToString() }
            : NoLane;
    }
}
