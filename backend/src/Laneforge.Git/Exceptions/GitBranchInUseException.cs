namespace Laneforge.Git.Exceptions;

public sealed class GitBranchInUseException(string branch, string worktreePath)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Branch in use", GitErrorCodes.BranchInUse, $"Branch '{branch}' is checked out in '{worktreePath}'.")
{
    public string Branch { get; } = branch;
    public string WorktreePath { get; } = worktreePath;
}
