namespace Laneforge.Git.Exceptions;

public sealed class GitPathOutsideWorktreeException(string worktree, string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Path outside worktree", GitErrorCodes.PathOutsideWorktree, $"Path '{path}' is outside worktree '{worktree}'.")
{
    public string Worktree { get; } = worktree;
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path }, { "worktree", worktree } };
}
