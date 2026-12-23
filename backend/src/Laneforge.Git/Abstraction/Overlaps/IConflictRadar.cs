namespace Laneforge.Git.Abstraction.Overlaps;

public interface IConflictRadar
{
    Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ReadBaseConflictsAsync(string repositoryPath, string baseCommit, string headCommit, CancellationToken cancellationToken);
    IReadOnlyList<RadarOverlap> FindOverlaps(IReadOnlyList<RadarLaneChanges> lanes);
}
