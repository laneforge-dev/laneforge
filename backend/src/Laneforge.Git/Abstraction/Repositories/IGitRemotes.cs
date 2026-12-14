namespace Laneforge.Git.Abstraction.Repositories;

public interface IGitRemotes
{
    Task<string?> UrlAsync(string remote, CancellationToken cancellationToken);
    Task<string?> DefaultBranchAsync(string remote, CancellationToken cancellationToken);
    Task FetchAsync(string remote, CancellationToken cancellationToken);
}
