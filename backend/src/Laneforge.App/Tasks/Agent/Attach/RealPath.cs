namespace Laneforge.App.Tasks.Agent.Attach;

internal static class RealPath
{
    private const int MaxLinks = 40;

    public static string? TryResolve(string path)
    {
        var resolved = Path.GetFullPath(path);
        for (var links = 0; links <= MaxLinks; links++)
        {
            if (FollowFirstLink(resolved) is not { } followed)
            {
                return resolved;
            }

            resolved = followed;
        }

        return null;
    }

    private static string? FollowFirstLink(string path)
    {
        var current = Path.GetPathRoot(path)!;
        var segments = path[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        for (var index = 0; index < segments.Length; index++)
        {
            var parent = current;
            current = Path.Combine(parent, segments[index]);
            if (new FileInfo(current).LinkTarget is { } target)
            {
                return Path.GetFullPath(Path.Combine([parent, target, .. segments[(index + 1)..]]));
            }
        }

        return null;
    }
}
