using Laneforge.Git.Models.Status;

namespace Laneforge.Git.Models.Overlaps;

public sealed record RadarLaneChanges(
    string Key,
    string DisplayName,
    string HeadCommit,
    string? MergeBase,
    GitDivergence Divergence,
    bool HasUncommittedChanges,
    IReadOnlyList<RadarChangedFile> Files,
    IReadOnlyDictionary<string, GitFileDiff> Diffs,
    GitOperationKind Operation = GitOperationKind.None,
    int ConflictCount = 0);
