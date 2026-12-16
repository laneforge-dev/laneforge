using Laneforge.App.Mappers;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Changes;

namespace Laneforge.App.Workspaces.LaneGit;

internal static class LaneGitResults
{
    public static LaneGitResultContract Succeeded(DisplayText output) => new(LaneGitOutcomeContract.Succeeded, Mapper.Map(output), [], null);

    public static LaneGitResultContract Failed(DisplayText output) => new(LaneGitOutcomeContract.Failed, Mapper.Map(output), [], null);

    public static LaneGitResultContract Conflict(IReadOnlyList<string> files, string? resolvePrompt) =>
        new(LaneGitOutcomeContract.Conflict, Mapper.Map(LaneGitTexts.MergeWouldConflict), files, resolvePrompt);

    public static LaneGitResultContract From(GitMergeResult result) => result.Outcome switch
    {
        GitMergeOutcome.UpToDate => Succeeded(LaneGitTexts.UpToDate),
        GitMergeOutcome.Conflicts => Conflict(result.ConflictedFiles, null),
        _ => Succeeded(LaneGitTexts.Merged(result.HeadCommit))
    };
}
