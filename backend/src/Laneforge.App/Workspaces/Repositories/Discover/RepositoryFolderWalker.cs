namespace Laneforge.App.Workspaces.Repositories.Discover;

internal static class RepositoryFolderWalker
{
    public const int MaxDepth = 3;

    private const string GitFolder = ".git";
    private const string RootRelativePath = ".";
    private const string NodeModules = "node_modules";

    private static readonly EnumerationOptions ChildFolders = new()
    {
        IgnoreInaccessible = true,
        RecurseSubdirectories = false,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint
    };

    public static IReadOnlyList<RepositoryFolder> Find(string root, CancellationToken cancellationToken)
    {
        var found = new List<RepositoryFolder>();
        var current = new List<RepositoryFolder> { new(root, RootRelativePath) };
        for (var depth = 0; current.Count > 0; depth++)
        {
            var next = new List<RepositoryFolder>();
            foreach (var folder in current)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var gitPath = Path.Combine(folder.Path, GitFolder);
                if (Directory.Exists(gitPath))
                {
                    found.Add(folder);
                    continue;
                }

                if (File.Exists(gitPath) || depth == MaxDepth)
                {
                    continue;
                }

                AddChildren(folder, depth, next);
            }

            current = next;
        }

        return found;
    }

    private static void AddChildren(RepositoryFolder folder, int depth, List<RepositoryFolder> next)
    {
        try
        {
            foreach (var child in Directory.EnumerateDirectories(folder.Path, "*", ChildFolders))
            {
                var name = Path.GetFileName(child);
                if (name.StartsWith('.') || string.Equals(name, NodeModules, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                next.Add(new RepositoryFolder(child, depth == 0 ? name : Path.Join(folder.RelativePath, name)));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }
}
