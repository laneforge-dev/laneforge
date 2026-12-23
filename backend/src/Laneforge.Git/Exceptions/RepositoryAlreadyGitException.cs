namespace Laneforge.Git.Exceptions;

public sealed class RepositoryAlreadyGitException(string path)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Already a Git repository", GitErrorCodes.RepositoryAlreadyGit, $"Folder '{path}' is already a Git repository.")
{
    public string Path { get; } = path;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "path", path } };
}
