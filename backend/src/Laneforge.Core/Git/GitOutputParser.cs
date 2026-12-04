namespace Laneforge.Core.Git;

internal static class GitOutputParser
{
    private const char Nul = '\0';
    private const string BranchRefPrefix = "refs/heads/";

    public static IReadOnlyList<GitWorktree> ParseWorktrees(string output)
    {
        List<GitWorktree> worktrees = [];
        foreach (var block in output.Split($"{Nul}{Nul}", StringSplitOptions.RemoveEmptyEntries))
        {
            string? path = null;
            var headCommit = string.Empty;
            string? branch = null;
            var isBare = false;
            var isPrunable = false;

            foreach (var line in block.Split(Nul, StringSplitOptions.RemoveEmptyEntries))
            {
                var (key, value) = SplitOnce(line, ' ');
                switch (key)
                {
                    case "worktree":
                        path = value;
                        break;
                    case "HEAD":
                        headCommit = value;
                        break;
                    case "branch":
                        branch = value.StartsWith(BranchRefPrefix, StringComparison.Ordinal)
                            ? value[BranchRefPrefix.Length..]
                            : value;
                        break;
                    case "bare":
                        isBare = true;
                        break;
                    case "prunable":
                        isPrunable = true;
                        break;
                }
            }

            if (path is not null)
            {
                worktrees.Add(new GitWorktree(path, headCommit, branch, worktrees.Count == 0, isBare, isPrunable));
            }
        }

        return worktrees;
    }

    public static IReadOnlyList<GitBranch> ParseBranches(string output) =>
    [
        .. output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => SplitOnce(line, Nul))
            .Where(parts => parts.Key.StartsWith(BranchRefPrefix, StringComparison.Ordinal))
            .Select(parts => new GitBranch(parts.Key[BranchRefPrefix.Length..], parts.Value))
    ];

    public static IReadOnlyList<GitFileChange> ParseNameStatus(string output)
    {
        var fields = output.Split(Nul, StringSplitOptions.RemoveEmptyEntries);
        List<GitFileChange> changes = [];
        for (var index = 0; index + 1 < fields.Length; index += 2)
        {
            var status = fields[index];
            var path = fields[index + 1];
            changes.Add(new GitFileChange(path, ToChangeKind(status[0])));
        }

        return changes;
    }

    public static IReadOnlyList<GitFileChange> ParsePorcelainStatus(string output)
    {
        List<GitFileChange> changes = [];
        foreach (var entry in output.Split(Nul, StringSplitOptions.RemoveEmptyEntries))
        {
            if (entry.Length < 4)
            {
                continue;
            }

            var indexStatus = entry[0];
            var worktreeStatus = entry[1];
            var path = entry[3..];

            var changeKind = (indexStatus, worktreeStatus) switch
            {
                ('?', '?') => FileChangeKind.Added,
                ('D', _) or (_, 'D') => FileChangeKind.Deleted,
                ('A', _) => FileChangeKind.Added,
                _ => FileChangeKind.Modified
            };

            changes.Add(new GitFileChange(path, changeKind));
        }

        return changes;
    }

    public static (int Behind, int Ahead) ParseLeftRightCount(string output)
    {
        var parts = output.Split(['\t', ' '], StringSplitOptions.RemoveEmptyEntries);
        return (int.Parse(parts[0]), int.Parse(parts[1]));
    }

    private static FileChangeKind ToChangeKind(char status) => status switch
    {
        'A' => FileChangeKind.Added,
        'D' => FileChangeKind.Deleted,
        _ => FileChangeKind.Modified
    };

    private static (string Key, string Value) SplitOnce(string text, char separator)
    {
        var index = text.IndexOf(separator);
        return index < 0 ? (text, string.Empty) : (text[..index], text[(index + 1)..]);
    }
}
