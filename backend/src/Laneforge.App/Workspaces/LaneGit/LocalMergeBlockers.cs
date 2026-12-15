using Laneforge.Git.Models.Changes;

namespace Laneforge.App.Workspaces.LaneGit;

internal static class LocalMergeBlockers
{
    public static string? Describe(GitLocalMergeBlocker blocker, string baseBranch) => blocker switch
    {
        GitLocalMergeBlocker.CheckoutNotOnBase => $"The main checkout is not on '{baseBranch}'. Switch it to '{baseBranch}' first.",
        GitLocalMergeBlocker.OperationInProgress => "The main checkout has a merge or rebase in progress.",
        GitLocalMergeBlocker.CheckoutDirty => "The main checkout has uncommitted changes. Commit or stash them there first.",
        GitLocalMergeBlocker.BehindBase => $"The lane is behind '{baseBranch}'. Update it from '{baseBranch}' first.",
        GitLocalMergeBlocker.NothingToMerge => "The lane has no commits to merge.",
        _ => null
    };
}
