using Laneforge.Core.Store.Exceptions;
using Laneforge.Core.Git;
using Laneforge.Host.Features.Repositories.Models;

namespace Laneforge.Host.Features.Repositories.Services;

[SingletonService]
internal sealed class RepositoryRegistrationService(
    RepositoryLocator repositoryLocator,
    ILaneforgeDatabase database,
    TimeProvider timeProvider)
{
    public async Task<RepositoryRegistration> RegisterAsync(
        string path,
        string? baseBranch,
        CancellationToken cancellationToken)
    {
        var located = await repositoryLocator.LocateAsync(path, baseBranch, cancellationToken);
        if (await database.Repositories.FindByPathAsync(located.MainWorktreePath, cancellationToken) is { } existing)
        {
            return new RepositoryRegistration(existing, Added: false);
        }

        var repository = new StoredRepository(
            Guid.NewGuid(),
            located.MainWorktreePath,
            Path.GetFileName(located.MainWorktreePath),
            located.BaseBranch,
            timeProvider.GetUtcNow());
        try
        {
            database.Repositories.Add(repository);
            await database.SaveChangesAsync(cancellationToken);
            return new RepositoryRegistration(repository, Added: true);
        }
        catch (StoreConflictException)
        {
            var registered = await database.Repositories.FindByPathAsync(located.MainWorktreePath, cancellationToken)
                             ?? throw new InvalidOperationException($"Repository '{located.MainWorktreePath}' was not found after a conflict.");
            return new RepositoryRegistration(registered, Added: false);
        }
    }
}
