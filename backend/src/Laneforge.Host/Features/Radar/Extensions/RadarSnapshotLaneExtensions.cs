using Laneforge.Host.Features.Radar.Exceptions;

namespace Laneforge.Host.Features.Radar.Extensions;

internal static class RadarSnapshotLaneExtensions
{
    extension(RadarSnapshotContract snapshot)
    {
        internal bool HasLane(string laneId) =>
            snapshot.Lanes.Any(candidate =>
                string.Equals(candidate.Id, laneId, StringComparison.Ordinal)
                || string.Equals(candidate.Name, laneId, StringComparison.Ordinal));

        internal LaneContract GetLane(string laneId) =>
            snapshot.Lanes.FirstOrDefault(candidate => string.Equals(candidate.Id, laneId, StringComparison.Ordinal))
            ?? snapshot.Lanes.FirstOrDefault(candidate => string.Equals(candidate.Name, laneId, StringComparison.Ordinal))
            ?? throw new LaneNotFoundException(snapshot.RepositoryId, laneId);
    }
}
