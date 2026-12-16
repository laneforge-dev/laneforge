using Laneforge.Contracts.Common;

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
    DisplayTextContract? Error,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ArchivedAt,
    DateTimeOffset? MergedAt,
    bool DeletionPending);
