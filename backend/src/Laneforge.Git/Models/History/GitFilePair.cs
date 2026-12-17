namespace Laneforge.Git.Models.History;

public sealed class GitFilePair(GitFileContent? Base, GitFileContent? Head) : IDisposable
{
    public GitFileContent? Base { get; } = Base;
    public GitFileContent? Head { get; } = Head;

    public void Dispose()
    {
        Base?.Dispose();
        Head?.Dispose();
    }
}
