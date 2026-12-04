namespace Laneforge.Core.Git.Exceptions;

internal sealed class BareRepositoryException(string path)
    : RepositoryResolutionException("Bare repositories are not supported.")
{
    public string Path { get; } = path;
}
