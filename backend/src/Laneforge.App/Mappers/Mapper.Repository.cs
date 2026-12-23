using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static RepositoryContract Map(RepositoryRecord repository, Guid mainLaneId, IReadOnlyList<RepositoryTaskPrefixRecord> prefixes)
    {
        string? defaultPrefix = null;
        var names = new List<string>(prefixes.Count);
        foreach (var prefix in prefixes)
        {
            names.Add(prefix.Prefix);
            if (prefix.IsDefault)
            {
                defaultPrefix = prefix.Prefix;
            }
        }

        return new(repository.Id, repository.Name, repository.Path, repository.BaseBranch, mainLaneId, repository.RegisteredAt, defaultPrefix, names);
    }

    public static RepositoryTaskPrefixContract Map(RepositoryTaskPrefixRecord prefix, RepositoryTaskPrefixUsage? usage) =>
        new(prefix.Prefix, prefix.IsDefault, usage?.Count ?? 0, usage?.First, usage?.Last);
}
