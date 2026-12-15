using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Changes;

namespace Laneforge.App.Workspaces.LaneGit;

internal static class LaneGitResults
{
    public static LaneGitResultContract Succeeded(string output) => new(LaneGitOutcomeContract.Succeeded, output, [], null);

    public static LaneGitResultContract Failed(string output) => new(LaneGitOutcomeContract.Failed, output, [], null);

    public static LaneGitResultContract Conflict(IReadOnlyList<string> files, string? resolvePrompt) =>
        new(LaneGitOutcomeContract.Conflict, "Nothing was changed: the merge would conflict.", files, resolvePrompt);

    public static LaneGitResultContract From(GitMergeResult result) => result.Outcome switch
    {
        GitMergeOutcome.UpToDate => Succeeded("Already up to date."),
        GitMergeOutcome.Conflicts => Conflict(result.ConflictedFiles, null),
        _ => Succeeded(result.HeadCommit is { Length: > 0 } head ? $"Merged. HEAD is now {Short(head)}." : "Merged.")
    };

    public static string Short(string sha) => sha.Length > 7 ? sha[..7] : sha;
}
