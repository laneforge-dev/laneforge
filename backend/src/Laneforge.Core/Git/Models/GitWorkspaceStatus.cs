namespace Laneforge.Core.Git.Models;

internal sealed record GitWorkspaceStatus(
    string? Branch,
    int AheadOfBase,
    int BehindBase,
    string? Upstream,
    int AheadOfUpstream,
    int BehindUpstream,
    string? OriginUrl,
    IReadOnlyList<GitFileChange> UncommittedFiles,
    GitOperationKind Operation,
    IReadOnlyList<string> ConflictedFiles,
    bool ConflictMarkersRemain,
    IReadOnlyList<string> CommitSubjects);
