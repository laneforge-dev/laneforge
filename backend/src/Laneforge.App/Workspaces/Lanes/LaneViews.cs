using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Mapping;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Lanes;

[ScopedService]
internal sealed class LaneViews(ILaneforgeStore store, RadarState radar)
{
    public async Task<LaneContract> ToContractAsync(LaneRecord lane, CancellationToken cancellationToken)
    {
        var lanes = await ToContractsAsync(lane.RepositoryId, [lane], cancellationToken);
        return lanes[0];
    }

    public async Task<IReadOnlyList<LaneContract>> ToContractsAsync(Guid repositoryId, IReadOnlyList<LaneRecord> lanes, CancellationToken cancellationToken)
    {
        var pending = await store.LaneDeletions.WaitingLaneIdsAsync(repositoryId, cancellationToken);
        var snapshot = radar.Find(repositoryId);
        var result = new LaneContract[lanes.Count];
        for (var index = 0; index < lanes.Count; index++)
        {
            var lane = lanes[index];
            result[index] = LaneMapper.ToContract(lane, FindChanges(snapshot, lane.Id), pending.Contains(lane.Id));
        }

        return result;
    }

    private static RadarLaneChanges? FindChanges(RadarSnapshot? snapshot, Guid laneId)
    {
        if (snapshot is null)
        {
            return null;
        }

        foreach (var lane in snapshot.Lanes)
        {
            if (lane.Lane.Id == laneId)
            {
                return lane.Changes;
            }
        }

        return null;
    }
}
