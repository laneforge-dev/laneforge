namespace Laneforge.Git.Overlaps;

[SingletonService(typeof(IConflictRadar))]
internal sealed class ConflictRadar(LaneChangeReader reader) : IConflictRadar
{
    public Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken) =>
        reader.ReadAsync(query, cancellationToken);

    public IReadOnlyList<RadarOverlap> FindOverlaps(IReadOnlyList<RadarLaneChanges> lanes) =>
        OverlapDetector.Detect(lanes);
}
