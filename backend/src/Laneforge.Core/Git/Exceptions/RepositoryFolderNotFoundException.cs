namespace Laneforge.Core.Git.Exceptions;

internal sealed class RepositoryFolderNotFoundException(string path)
    : RepositoryResolutionException($"The folder '{path}' does not exist.")
{
    public string Path { get; } = path;
}
