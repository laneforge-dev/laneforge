namespace Laneforge.Contracts.Features.LaneGit.Models;

public sealed record LaneGitStatusContract(
    string? Branch,
    string BaseBranch,
    int AheadOfBase,
    int BehindBase,
    string? Upstream,
    int AheadOfUpstream,
    int BehindUpstream,
    bool HasRemote,
    IReadOnlyList<LaneGitFileContract> UncommittedFiles,
    LaneGitOperationContract Operation,
    IReadOnlyList<string> ConflictedFiles,
    bool ConflictMarkersRemain,
    bool AgentRunning,
    string? LocalMergeBlocker,
    IReadOnlyList<string> CommitSubjects);
