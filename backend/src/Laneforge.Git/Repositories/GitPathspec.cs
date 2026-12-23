namespace Laneforge.Git.Repositories;

internal static class GitPathspec
{
    public static void EnsureInside(IPathRules pathRules, string root, IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path)
                || !pathRules.IsSameOrUnder(Path.GetFullPath(Path.Combine(root, path)), root)
                || pathRules.AreSame(Path.GetFullPath(Path.Combine(root, path)), root))
            {
                throw new GitPathOutsideWorktreeException(root, path);
            }
        }
    }

    public static void DeleteFiles(string root, IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            var fullPath = Path.Combine(root, path);
            if (File.Exists(fullPath))
            {
                File.SetAttributes(fullPath, FileAttributes.Normal);
                File.Delete(fullPath);
            }
            else if (Directory.Exists(fullPath))
            {
                GitFileSystem.DeleteDirectory(fullPath);
            }
        }
    }
}
