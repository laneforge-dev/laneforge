using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static RadarSnapshotContract Map(RadarSnapshot snapshot, DateTimeOffset analyzedAt)
    {
        var lanes = new LaneContract[snapshot.Lanes.Count];
        for (var index = 0; index < lanes.Length; index++)
        {
            var lane = snapshot.Lanes[index];
            lanes[index] = Map(lane.Lane, snapshot.BaseBranch, lane.Changes, lane.DeletionPending, lane.Error, lane.BaseConflicts);
        }

        var overlaps = new OverlapContract[snapshot.Overlaps.Count];
        for (var index = 0; index < overlaps.Length; index++)
        {
            overlaps[index] = Map(snapshot.Overlaps[index], snapshot.Lanes);
        }

        return new RadarSnapshotContract(snapshot.RepositoryId, snapshot.BaseBranch, snapshot.BaseCommit, analyzedAt, lanes, overlaps, Map(snapshot.Error));
    }

    public static RadarSnapshotContract MapEmpty(Guid repositoryId, string baseBranch, DateTimeOffset analyzedAt) =>
        new(repositoryId, baseBranch, "", analyzedAt, [], [], null);
}
