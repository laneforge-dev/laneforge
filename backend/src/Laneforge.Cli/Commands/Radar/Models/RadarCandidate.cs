using Laneforge.Git.Models.Overlaps;

namespace Laneforge.Cli.Commands.Radar.Models;

internal sealed record RadarCandidate(RadarLaneQuery Query, bool IsBaseBranch)
{
    public const string BranchKind = "branch";
    public const string WorktreeKind = "worktree";

    public string Kind => Query.WorktreePath is null ? BranchKind : WorktreeKind;
}
