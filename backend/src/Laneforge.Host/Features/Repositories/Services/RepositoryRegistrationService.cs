using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Repositories.Exceptions;
using Laneforge.Host.Features.Repositories.Models;

namespace Laneforge.Host.Features.Repositories.Services;

[SingletonService]
internal sealed class RepositoryRegistrationService(
    IGitRepositoryReader gitReader,
    RepositoryLocator repositoryLocator,
    ILaneforgeDatabase database,
    TimeProvider timeProvider)
{
    public async Task<RepositoryRegistration> RegisterAsync(
        string path,
        string? baseBranch,
        CancellationToken cancellationToken)
    {
        if (!Directory.Exists(path))
        {
            throw new RepositoryRegistrationException(
                $"The folder '{path}' does not exist.",
                ErrorCodes.RepositoryPathNotFound);
        }

        var worktreeRoot = await gitReader.FindWorktreeRootAsync(path, cancellationToken)
                           ?? throw new RepositoryRegistrationException(
                               $"The folder '{path}' is not inside a git repository.",
                               ErrorCodes.RepositoryNotGit);

        var mainWorktree = await repositoryLocator.FindMainWorktreeAsync(worktreeRoot, cancellationToken);
        if (mainWorktree is null || mainWorktree.IsBare)
        {
            throw new RepositoryRegistrationException(
                "Bare repositories are not supported.",
                ErrorCodes.RepositoryBare);
        }

        var resolvedBaseBranch = await repositoryLocator.ResolveBaseBranchAsync(mainWorktree.Path, baseBranch, cancellationToken);
        if (resolvedBaseBranch is null)
        {
            throw new RepositoryRegistrationException(
                string.IsNullOrWhiteSpace(baseBranch)
                    ? "Neither 'main' nor 'master' exists. Pass the base branch explicitly."
                    : $"The base branch '{baseBranch}' does not exist.",
                ErrorCodes.RepositoryBaseBranchNotFound);
        }

        if (await database.Repositories.FindByPathAsync(mainWorktree.Path, cancellationToken) is { } existing)
        {
            return new RepositoryRegistration(existing, Added: false);
        }

        var repository = new StoredRepository(
            Guid.NewGuid(),
            mainWorktree.Path,
            Path.GetFileName(mainWorktree.Path),
            resolvedBaseBranch,
            timeProvider.GetUtcNow());
        try
        {
            database.Repositories.Add(repository);
            await database.SaveChangesAsync(cancellationToken);
            return new RepositoryRegistration(repository, Added: true);
        }
        catch (StoreConflictException)
        {
            var registered = await database.Repositories.FindByPathAsync(mainWorktree.Path, cancellationToken)
                             ?? throw new InvalidOperationException($"Repository '{mainWorktree.Path}' was not found after a conflict.");
            return new RepositoryRegistration(registered, Added: false);
        }
    }

}
