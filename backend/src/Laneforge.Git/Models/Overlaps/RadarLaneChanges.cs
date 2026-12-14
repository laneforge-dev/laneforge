namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarLaneChanges(
    string Key,
    string HeadCommit,
    string? MergeBase,
    GitDivergence Divergence,
    bool HasUncommittedChanges,
    IReadOnlyList<RadarChangedFile> Files,
    IReadOnlyDictionary<string, GitFileDiff> Diffs);
