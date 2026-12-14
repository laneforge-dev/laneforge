using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Repositories.Persistence;

internal static class RepositoryQueries
{
    public static IQueryable<RepositoryRecord> Active(this IQueryable<RepositoryRecord> repositories) =>
        repositories.Where(repository => repository.DeletedAt == null);
}
