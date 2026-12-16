namespace Laneforge.Git.Exceptions;

public sealed class GitWorktreeDirtyException(string path)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Worktree has changes", GitErrorCodes.WorktreeDirty, $"Worktree '{path}' contains modified or untracked files.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
