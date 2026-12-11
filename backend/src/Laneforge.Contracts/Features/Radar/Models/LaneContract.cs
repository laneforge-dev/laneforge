namespace Laneforge.Contracts.Features.Radar.Models;

public sealed record LaneContract(
    string Id,
    string Name,
    LaneKindContract Kind,
    string? Branch,
    string? WorktreePath,
    bool IsMainWorktree,
    string HeadCommit,
    int AheadBy,
    int BehindBy,
    bool HasUncommittedChanges,
    IReadOnlyList<ChangedFileContract> ChangedFiles,
    string? Error,
    DateTimeOffset? ArchivedAt);
