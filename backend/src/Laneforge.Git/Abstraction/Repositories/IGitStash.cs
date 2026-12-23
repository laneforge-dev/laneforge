namespace Laneforge.Git.Abstraction.Repositories;

public interface IGitStash
{
    Task<IReadOnlyList<GitStashEntry>> ListAsync(bool includeFiles, CancellationToken cancellationToken);
    Task<IReadOnlyList<GitFileChange>> FilesAsync(string stashCommit, CancellationToken cancellationToken);
    Task PushAsync(string message, CancellationToken cancellationToken);
}
