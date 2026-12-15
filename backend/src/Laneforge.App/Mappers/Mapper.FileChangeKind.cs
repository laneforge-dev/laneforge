using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static FileChangeKindContract Map(GitChangeKind kind) => kind switch
    {
        GitChangeKind.Added => FileChangeKindContract.Added,
        GitChangeKind.Deleted => FileChangeKindContract.Deleted,
        _ => FileChangeKindContract.Modified
    };
}
