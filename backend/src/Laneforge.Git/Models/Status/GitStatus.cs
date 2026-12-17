namespace Laneforge.Git.Models.Status;

public sealed record GitStatus(
    string? Branch,
    string? HeadCommit,
    GitDivergence? Base,
    GitUpstream? Upstream,
    string? OriginUrl,
    IReadOnlyList<GitFileChange> Uncommitted,
    GitOperationKind Operation,
    IReadOnlyList<string> ConflictedFiles,
    bool ConflictMarkersRemain,
    IReadOnlyList<string> CommitSubjects);
