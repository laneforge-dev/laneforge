namespace Laneforge.Git.Models.Changes;

public sealed record GitMergeResult(GitMergeOutcome Outcome, IReadOnlyList<string> ConflictedFiles, string? HeadCommit);
