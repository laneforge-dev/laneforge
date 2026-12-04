using Laneforge.Host.Features.Repositories.Exceptions;

namespace Laneforge.Host.Features.Repositories.Extensions;

internal static class RepositoryStoreExtensions
{
    extension(IStoreSet<StoredRepository> repositories)
    {
        internal async Task<StoredRepository> GetRequiredAsync(Guid repositoryId, CancellationToken cancellationToken) =>
            await repositories.FindAsync(repositoryId, cancellationToken)
            ?? throw new RepositoryNotFoundException(repositoryId);
    }
}
