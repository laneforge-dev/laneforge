using Laneforge.Core.Git;

namespace Laneforge.Host.Features.Agents.Services;

[SingletonService]
internal sealed class AgentRepositoryResolver(
    ILaneforgeDatabase database,
    RepositoryLocator repositoryLocator,
    IPathRules pathRules)
{
    private const string PrivatePrefix = "/private/";

    public async Task<(Guid? RepositoryId, Guid? LaneId)> ResolveAsync(string? cwd, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(cwd) || !Directory.Exists(cwd))
        {
            return (null, null);
        }

        var mainWorktree = await repositoryLocator.FindMainWorktreeAsync(cwd, cancellationToken);
        if (mainWorktree is null
            || await database.Repositories.FindByPathAsync(mainWorktree.Path, cancellationToken) is not { } repository)
        {
            return (null, null);
        }

        var path = Normalize(cwd);
        var lane = (await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken))
            .Where(candidate => pathRules.IsSameOrUnder(path, Normalize(candidate.WorktreePath)))
            .MaxBy(candidate => candidate.WorktreePath.Length);
        return (repository.Id, lane?.Id);
    }

    private string Normalize(string path)
    {
        var full = pathRules.Normalize(Path.GetFullPath(path));
        return full.StartsWith(PrivatePrefix, StringComparison.Ordinal) ? full[(PrivatePrefix.Length - 1)..] : full;
    }
}
