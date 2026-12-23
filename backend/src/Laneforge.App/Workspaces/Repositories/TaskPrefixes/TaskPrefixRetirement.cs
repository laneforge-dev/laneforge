using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.Repositories.TaskPrefixes;

internal static class TaskPrefixRetirement
{
    public static void RetireTaskPrefix(this ILaneforgeStore store, RepositoryTaskPrefixRecord prefix)
    {
        store.RepositoryTaskPrefixes.Remove(prefix);
        store.RetiredTaskPrefixes.Add(new RetiredTaskPrefixRecord { Prefix = prefix.Prefix, NextNumber = prefix.NextNumber });
    }

    public static async Task ReviveTaskPrefixAsync(this ILaneforgeStore store, RepositoryTaskPrefixRecord added, CancellationToken cancellationToken)
    {
        var name = added.Prefix;
        if (await store.RetiredTaskPrefixes.FirstOrDefaultAsync(row => row.Prefix == name, cancellationToken) is { } retired)
        {
            added.NextNumber = retired.NextNumber;
            store.RetiredTaskPrefixes.Remove(retired);
        }

        store.RepositoryTaskPrefixes.Add(added);
    }
}
