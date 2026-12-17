namespace Laneforge.Testing.Git;

public static class GitAssertions
{
    public static void HaveBranch(GitTestRepository repository, string branch, bool expected = true)
    {
        var exists = repository.TryGit(null, "rev-parse", "--verify", "--quiet", $"refs/heads/{branch}") is not null;
        if (exists != expected)
        {
            throw new InvalidOperationException(expected ? $"Branch '{branch}' is missing." : $"Branch '{branch}' exists.");
        }
    }

    public static void HaveNoPendingRefs(GitTestRepository repository)
    {
        var refs = repository.Git(null, "for-each-ref", "--format=%(refname)", "refs/laneforge/").Trim();
        if (refs.Length > 0)
        {
            throw new InvalidOperationException($"Pending refs left: {refs}");
        }
    }

    public static void HaveNoStagingFolders(GitTestRepository repository)
    {
        var common = Path.GetFullPath(Path.Combine(repository.Path, repository.Git(null, "rev-parse", "--git-common-dir").Trim()));
        var staging = Path.Combine(common, "laneforge", "staging");
        if (Directory.Exists(staging) && Directory.EnumerateFileSystemEntries(staging).Any())
        {
            throw new InvalidOperationException($"Staging folder not empty: {staging}");
        }

        foreach (var fallback in Directory.EnumerateDirectories(repository.RootPath, ".laneforge-staging", SearchOption.AllDirectories))
        {
            throw new InvalidOperationException($"Fallback staging folder left: {fallback}");
        }
    }

    public static void HaveWorktreeAt(GitTestRepository repository, string path, string? branch)
    {
        var list = repository.Git(null, "worktree", "list", "--porcelain");
        var full = Path.GetFullPath(path);
        var blocks = list.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
        foreach (var block in blocks)
        {
            var lines = block.Split('\n');
            var worktree = Path.GetFullPath(lines[0]["worktree ".Length..]);
            if (!SamePath(worktree, full))
            {
                continue;
            }

            if (branch is not null && !lines.Contains($"branch refs/heads/{branch}"))
            {
                throw new InvalidOperationException($"Worktree at '{path}' is not on '{branch}'.");
            }

            return;
        }

        throw new InvalidOperationException($"No worktree at '{path}'.");
    }

    public static void HaveCleanIndex(GitTestRepository repository, string? worktreePath = null)
    {
        var status = repository.Git(worktreePath, "status", "--porcelain").Trim();
        if (status.Length > 0)
        {
            throw new InvalidOperationException($"Worktree is not clean: {status}");
        }
    }

    public static bool SamePath(string left, string right) =>
        string.Equals(Canonical(left), Canonical(right), OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);

    private static string Canonical(string path)
    {
        var full = Path.GetFullPath(path).TrimEnd('/', '\\');
        return full.StartsWith("/private/", StringComparison.Ordinal) ? full["/private".Length..] : full;
    }
}
