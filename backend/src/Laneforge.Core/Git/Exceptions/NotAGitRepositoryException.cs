namespace Laneforge.Core.Git.Exceptions;

internal sealed class NotAGitRepositoryException(string path)
    : RepositoryResolutionException($"The folder '{path}' is not inside a git repository.")
{
    public string Path { get; } = path;
}
