using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.Workspaces.Models;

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
    DisplayTextContract? LocalMergeBlocker,
    IReadOnlyList<string> CommitSubjects);
