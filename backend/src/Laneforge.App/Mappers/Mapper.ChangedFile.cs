using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Mappers;

internal static partial class Mapper
{
    public static ChangedFileContract Map(RadarChangedFile file) =>
        new(file.Path, Map(file.Kind), file.Committed, file.Uncommitted, file.Additions, file.Deletions);

    public static IReadOnlyList<ChangedFileContract> Map(IReadOnlyList<RadarChangedFile> files)
    {
        var result = new ChangedFileContract[files.Count];
        for (var index = 0; index < files.Count; index++)
        {
            result[index] = Map(files[index]);
        }

        return result;
    }
}
