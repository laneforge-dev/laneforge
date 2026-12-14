namespace Laneforge.Git.Abstraction.Overlaps;

public interface IConflictRadar
{
    Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken);
    IReadOnlyList<RadarOverlap> FindOverlaps(IReadOnlyList<RadarLaneChanges> lanes);
}
