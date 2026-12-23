namespace Laneforge.Git.Exceptions;

public sealed class NotAGitRepositoryException(string path)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Not a Git repository", GitErrorCodes.RepositoryNotGit, $"Folder '{path}' is not a Git repository.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
