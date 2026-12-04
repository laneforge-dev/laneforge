namespace Laneforge.Host.Abstraction.Radar;

internal interface ILaneContentCache
{
    Task<string> GetMergeBaseAsync(
        string repositoryPath,
        string baseCommit,
        string headCommit,
        Func<CancellationToken, Task<string>> load,
        CancellationToken cancellationToken);

    Task<string?> GetCommittedFileAsync(
        string repositoryPath,
        string commit,
        string path,
        Func<CancellationToken, Task<string?>> load,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>?> GetCommitParentsAsync(
        string repositoryPath,
        string commit,
        Func<CancellationToken, Task<IReadOnlyList<string>?>> load,
        CancellationToken cancellationToken);

    Task<string?> GetWorktreeFileAsync(
        string fullPath,
        Func<CancellationToken, Task<string?>> load,
        CancellationToken cancellationToken);

    void InvalidatePath(string fullPath, bool includeChildren);
}
