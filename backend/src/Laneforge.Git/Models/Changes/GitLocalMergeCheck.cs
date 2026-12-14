namespace Laneforge.Git.Models.Changes;

public sealed record GitLocalMergeCheck(GitLocalMergeBlocker Blocker, int CommitsToMerge);
