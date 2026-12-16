namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarLaneQuery(string Key, string DisplayName, string RepositoryPath, string BaseCommit, string HeadCommit, string? WorktreePath)
{
    public RadarMergeBase? MergeBase { get; init; }

    public bool IncludeUncommitted => WorktreePath is not null;
}
