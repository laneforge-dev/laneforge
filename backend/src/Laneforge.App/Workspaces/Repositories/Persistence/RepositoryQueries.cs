using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Repositories.Persistence;

internal static class RepositoryQueries
{
    public static IQueryable<RepositoryRecord> Active(this IQueryable<RepositoryRecord> repositories) =>
        repositories.Where(repository => repository.DeletedAt == null);

    public static async Task<RepositoryRecord> GetAsync(this IQueryable<RepositoryRecord> repositories, Guid repositoryId, CancellationToken cancellationToken) =>
        await repositories.FindAsync(repositoryId, cancellationToken) ?? throw new RepositoryNotFoundException(repositoryId);

    public static Task<RepositoryRecord?> FindAsync(this IQueryable<RepositoryRecord> repositories, Guid repositoryId, CancellationToken cancellationToken) =>
        repositories.Active().FirstOrDefaultAsync(repository => repository.Id == repositoryId, cancellationToken);

    public static async Task<RepositoryRecord> GetActiveByPathAsync(this IQueryable<RepositoryRecord> repositories, string path, CancellationToken cancellationToken) =>
        await repositories.Active().FirstOrDefaultAsync(repository => repository.Path == path, cancellationToken)
        ?? throw new RepositoryNotFoundException(Guid.Empty);

    public static Task<IReadOnlyList<RepositoryRecord>> OrderedAsync(this IQueryable<RepositoryRecord> repositories, CancellationToken cancellationToken) =>
        repositories.Active().OrderBy(repository => repository.Name).ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<Guid>> AllIdsAsync(this IQueryable<RepositoryRecord> repositories, CancellationToken cancellationToken)
    {
        var rows = await repositories.Active().ToListAsync(cancellationToken);
        var ids = new List<Guid>(rows.Count);
        foreach (var row in rows)
        {
            ids.Add(row.Id);
        }

        return ids;
    }
}
