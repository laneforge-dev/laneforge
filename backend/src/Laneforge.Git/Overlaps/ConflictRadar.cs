namespace Laneforge.Git.Overlaps;

[SingletonService(typeof(IConflictRadar))]
internal sealed class ConflictRadar(LaneChangeReader reader, GitServices services) : IConflictRadar
{
    public Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken) =>
        reader.ReadAsync(query, cancellationToken);

    public async Task<IReadOnlyList<string>> ReadBaseConflictsAsync(string repositoryPath, string baseCommit, string headCommit, CancellationToken cancellationToken)
    {
        var repository = new GitContext(services, repositoryPath, null, false);
        var preflight = await GitMergeOperations.PreflightBetweenAsync(repository, baseCommit, headCommit, cancellationToken);
        return preflight.IsClean ? [] : preflight.ConflictedFiles;
    }

    public IReadOnlyList<RadarOverlap> FindOverlaps(IReadOnlyList<RadarLaneChanges> lanes) =>
        OverlapDetector.Detect(lanes);
}
