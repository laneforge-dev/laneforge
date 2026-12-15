namespace Laneforge.Contracts.Workspaces.Models;

public sealed record LaneContract(
    Guid Id,
    Guid RepositoryId,
    string Name,
    LaneKind Kind,
    string? Branch,
    string? WorktreePath,
    string HeadCommit,
    int AheadBy,
    int BehindBy,
    bool HasUncommittedChanges,
    IReadOnlyList<ChangedFileContract> ChangedFiles,
    string? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset? MergedAt,
    bool DeletionPending);
