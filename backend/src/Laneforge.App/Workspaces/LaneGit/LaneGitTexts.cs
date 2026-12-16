using Laneforge.Git.Models.Changes;

namespace Laneforge.App.Workspaces.LaneGit;

internal static class LaneGitTexts
{
    private const string Branch = "branch";
    private const string BaseBranch = "baseBranch";
    private const string Commit = "commit";
    private const string Count = "count";
    private const string Number = "number";
    private const string Remote = "remote";

    public static readonly DisplayText UpToDate = DisplayText.Plain(TextCodes.LaneGitUpToDate, "Already up to date.");
    public static readonly DisplayText MergeWouldConflict = DisplayText.Plain(TextCodes.LaneGitMergeWouldConflict, "Nothing was changed: the merge would conflict.");
    public static readonly DisplayText NothingToAbort = DisplayText.Plain(TextCodes.LaneGitNothingToAbort, "Nothing to abort.");
    public static readonly DisplayText RebaseAborted = DisplayText.Plain(TextCodes.LaneGitRebaseAborted, "Rebase aborted.");
    public static readonly DisplayText MergeAborted = DisplayText.Plain(TextCodes.LaneGitMergeAborted, "Merge aborted.");

    public static DisplayText Merged(string? head) => head is { Length: > 0 }
        ? new DisplayText(TextCodes.LaneGitMerged, $"Merged. HEAD is now {Short(head)}.", new ErrorValues { { Commit, Short(head) } })
        : DisplayText.Plain(TextCodes.LaneGitMerged, "Merged.");

    public static DisplayText MergedLocally(string branch, string baseBranch) =>
        new(TextCodes.LaneGitMergedLocally, $"Merged '{branch}' into '{baseBranch}'.", new ErrorValues { { Branch, branch }, { BaseBranch, baseBranch } });

    public static DisplayText Committed(string sha) =>
        new(TextCodes.LaneGitCommitted, $"Committed {Short(sha)}.", new ErrorValues { { Commit, Short(sha) } });

    public static DisplayText Discarded(int files) =>
        new(TextCodes.LaneGitDiscarded, $"Discarded changes in {files} file(s).", new ErrorValues { { Count, files } });

    public static DisplayText Pushed(string branch, string remote) =>
        new(TextCodes.LaneGitPushed, $"Pushed '{branch}' to {remote}.", new ErrorValues { { Branch, branch }, { Remote, remote } });

    public static DisplayText PullRequestMerged(int number) =>
        new(TextCodes.LaneGitPullRequestMerged, $"Merged pull request #{number}.", new ErrorValues { { Number, number } });

    public static DisplayText PullRequestMergedBranchDeleted(int number, string branch) =>
        new(TextCodes.LaneGitPullRequestMergedBranchDeleted, $"Merged pull request #{number}. Deleted the remote branch '{branch}'.", new ErrorValues { { Number, number }, { Branch, branch } });

    public static DisplayText? Blocker(GitLocalMergeBlocker blocker, string baseBranch) => blocker switch
    {
        GitLocalMergeBlocker.CheckoutNotOnBase => new DisplayText(
            TextCodes.LaneGitCheckoutNotOnBase,
            $"The main checkout is not on '{baseBranch}'. Switch it to '{baseBranch}' first.",
            new ErrorValues { { BaseBranch, baseBranch } }),
        GitLocalMergeBlocker.OperationInProgress => DisplayText.Plain(TextCodes.LaneGitCheckoutOperationInProgress, "The main checkout has a merge or rebase in progress."),
        GitLocalMergeBlocker.CheckoutDirty => DisplayText.Plain(TextCodes.LaneGitCheckoutDirty, "The main checkout has uncommitted changes. Commit or stash them there first."),
        GitLocalMergeBlocker.BehindBase => new DisplayText(
            TextCodes.LaneGitBehindBase,
            $"The lane is behind '{baseBranch}'. Update it from '{baseBranch}' first.",
            new ErrorValues { { BaseBranch, baseBranch } }),
        GitLocalMergeBlocker.NothingToMerge => DisplayText.Plain(TextCodes.LaneGitNothingToMerge, "The lane has no commits to merge."),
        _ => null
    };

    private static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
