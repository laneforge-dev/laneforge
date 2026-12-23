using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Repositories.Exceptions;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Repositories.Persistence;

internal static class RepositoryTaskPrefixQueries
{
    public static Task<IReadOnlyList<RepositoryTaskPrefixRecord>> ForRepositoryAsync(this IQueryable<RepositoryTaskPrefixRecord> prefixes, Guid repositoryId, CancellationToken cancellationToken) =>
        prefixes.Where(prefix => prefix.RepositoryId == repositoryId).OrderBy(prefix => prefix.Position).ToListAsync(cancellationToken);

    public static async Task<Dictionary<Guid, List<RepositoryTaskPrefixRecord>>> ByRepositoryAsync(this IQueryable<RepositoryTaskPrefixRecord> prefixes, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<RepositoryTaskPrefixRecord>>();
        foreach (var row in await prefixes.OrderBy(prefix => prefix.Position).ToListAsync(cancellationToken))
        {
            if (!result.TryGetValue(row.RepositoryId, out var list))
            {
                list = [];
                result[row.RepositoryId] = list;
            }

            list.Add(row);
        }

        return result;
    }

    public static RepositoryTaskPrefixRecord? Find(this IReadOnlyList<RepositoryTaskPrefixRecord> prefixes, string prefix)
    {
        foreach (var row in prefixes)
        {
            if (string.Equals(row.Prefix, prefix, StringComparison.Ordinal))
            {
                return row;
            }
        }

        return null;
    }

    public static RepositoryTaskPrefixRecord Get(this IReadOnlyList<RepositoryTaskPrefixRecord> prefixes, string prefix) =>
        prefixes.Find(prefix) ?? throw new TaskPrefixNotFoundException(prefix);

    public static RepositoryTaskPrefixRecord? Default(this IReadOnlyList<RepositoryTaskPrefixRecord> prefixes)
    {
        foreach (var row in prefixes)
        {
            if (row.IsDefault)
            {
                return row;
            }
        }

        return prefixes.Count > 0 ? prefixes[0] : null;
    }
}
