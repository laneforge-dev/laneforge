namespace Laneforge.Git.Models.Transactions;

[EnumText]
public enum GitBlockReason
{
    [Text("reference-exists")] ReferenceExists,
    [Text("worktree-exists")] WorktreeExists,
    [Text("worktree-missing")] WorktreeMissing,
    [Text("worktree-not-published")] WorktreeNotPublished,
    [Text("worktree-not-locked")] WorktreeNotLocked,
    [Text("branch-moved")] BranchMoved,
    [Text("head-moved")] HeadMoved,
    [Text("foreign-commits")] ForeignCommits,
    [Text("foreign-stash")] ForeignStash,
    [Text("pending-reference-moved")] PendingReferenceMoved
}
