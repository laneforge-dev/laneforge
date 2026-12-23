using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Workspaces.Models;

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
        var repository = await store.Repositories.GetAsync(repositoryId, cancellationToken);
        var pending = await store.LaneDeletions.WaitingLaneIdsAsync(repositoryId, cancellationToken);
        var snapshot = radar.Find(repositoryId);
        var result = new LaneContract[lanes.Count];
        for (var index = 0; index < lanes.Count; index++)
        {
            var lane = lanes[index];
            var radarLane = Find(snapshot, lane.Id);
            result[index] = Mapper.Map(lane, repository.BaseBranch, radarLane?.Changes, pending.Contains(lane.Id), null, radarLane?.BaseConflicts);
        }

        return result;
    }

    private static RadarLane? Find(RadarSnapshot? snapshot, Guid laneId)
    {
        if (snapshot is null)
        {
            return null;
        }

        foreach (var lane in snapshot.Lanes)
        {
            if (lane.Lane.Id == laneId)
            {
                return lane;
            }
        }

        return null;
    }
}
