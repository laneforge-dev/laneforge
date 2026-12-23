namespace Laneforge.App.Workspaces.Radar;

internal static class LaneGitDirectory
{
    private const string GitDirPrefix = "gitdir:";

    private static readonly string[] HeadFiles = ["HEAD", "MERGE_HEAD", "ORIG_HEAD", "REBASE_HEAD", "logs/HEAD"];

    private static readonly string[] OperationFolders = ["rebase-merge", "rebase-apply"];

    public static string? Find(string worktreePath)
    {
        var marker = Path.Combine(worktreePath, ".git");
        if (!File.Exists(marker))
        {
            return null;
        }

        string? line;
        try
        {
            using var reader = new StreamReader(marker);
            line = reader.ReadLine();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }

        if (line is null || !line.StartsWith(GitDirPrefix, StringComparison.Ordinal))
        {
            return null;
        }

        var target = line[GitDirPrefix.Length..].Trim();
        if (target.Length == 0)
        {
            return null;
        }

        var full = Path.GetFullPath(Path.IsPathRooted(target) ? target : Path.Combine(worktreePath, target));
        return Directory.Exists(full) ? full : null;
    }

    public static bool TracksHead(string? relativeName)
    {
        if (string.IsNullOrEmpty(relativeName))
        {
            return false;
        }

        var name = relativeName.Replace('\\', '/');
        foreach (var file in HeadFiles)
        {
            if (string.Equals(name, file, StringComparison.Ordinal))
            {
                return true;
            }
        }

        foreach (var folder in OperationFolders)
        {
            if (name.StartsWith(folder, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
