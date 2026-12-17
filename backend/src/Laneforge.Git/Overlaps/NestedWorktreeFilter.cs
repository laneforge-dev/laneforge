namespace Laneforge.Git.Overlaps;

internal static class NestedWorktreeFilter
{
    public static IReadOnlyList<GitFileChange> Apply(StatusParseResult status)
    {
        if (status.UntrackedDirectories.Count == 0)
        {
            return status.Files;
        }

        var directories = new HashSet<string>(status.UntrackedDirectories, StringComparer.Ordinal);
        List<GitFileChange> files = new(status.Files.Count);
        foreach (var file in status.Files)
        {
            if (!directories.Contains(file.Path))
            {
                files.Add(file);
            }
        }

        return files;
    }
}
