namespace Laneforge.Core.Radar.Models;

internal sealed record Lane(
    string Id,
    string Name,
    LaneKind Kind,
    string? Branch,
    string? WorktreePath,
    bool IsMainWorktree,
    string HeadCommit,
    int AheadBy,
    int BehindBy,
    bool HasUncommittedChanges,
    IReadOnlyList<ChangedFile> ChangedFiles,
    string? Error)
{
    public IReadOnlyDictionary<string, GitFileDiff> Diffs { get; init; } = new Dictionary<string, GitFileDiff>(StringComparer.Ordinal);
}
