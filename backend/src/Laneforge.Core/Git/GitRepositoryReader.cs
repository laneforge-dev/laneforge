using System.Globalization;

namespace Laneforge.Core.Git;

[SingletonService(typeof(IGitRepositoryReader))]
internal sealed class GitRepositoryReader(IGitCommandRunner git, IPathRules pathRules) : IGitRepositoryReader
{
    private const string RemoteName = "origin";
    private static readonly int[] AbsentRefExitCodes = [0, 1, 128];

    public async Task<string?> FindWorktreeRootAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var output = await git.RunAsync(path, ["rev-parse", "--show-toplevel"], cancellationToken);
            return pathRules.Normalize(output.Trim());
        }
        catch (GitCommandException exception) when (IsNotWorktree(exception.StandardError))
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<GitWorktree>> GetWorktreesAsync(string repositoryPath, CancellationToken cancellationToken) =>
    [
        .. GitOutputParser.ParseWorktrees(
                await git.RunAsync(repositoryPath, ["worktree", "list", "--porcelain", "-z"], cancellationToken))
            .Select(worktree => worktree with { Path = pathRules.Normalize(worktree.Path) })
    ];

    public async Task<IReadOnlyList<GitBranch>> GetLocalBranchesAsync(string repositoryPath, CancellationToken cancellationToken) =>
        GitOutputParser.ParseBranches(
            await git.RunAsync(
                repositoryPath,
                ["for-each-ref", "--format=%(refname)%00%(objectname)", "refs/heads"],
                cancellationToken));

    public Task<string?> FindBranchCommitAsync(string repositoryPath, string branch, CancellationToken cancellationToken) =>
        ResolveCommitAsync(repositoryPath, $"refs/heads/{branch}", cancellationToken);

    public async Task<string?> GetCurrentBranchAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        var output = await git.RunAsync(repositoryPath, ["branch", "--show-current"], cancellationToken);
        return string.IsNullOrWhiteSpace(output) ? null : output.Trim();
    }

    public async Task<string?> FindRemoteDefaultBranchAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        var output = (await git.RunAsync(
                repositoryPath,
                ["symbolic-ref", "--quiet", "--short", $"refs/remotes/{RemoteName}/HEAD"],
                AbsentRefExitCodes,
                cancellationToken))
            .Trim();
        return output.StartsWith($"{RemoteName}/", StringComparison.Ordinal) && output.Length > RemoteName.Length + 1
            ? output[(RemoteName.Length + 1)..]
            : null;
    }

    public async Task<DateTimeOffset?> GetLastCommitDateAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        var output = (await git.RunAsync(repositoryPath, ["log", "-1", "--format=%cI"], AbsentRefExitCodes, cancellationToken)).Trim();
        return DateTimeOffset.TryParse(output, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;
    }

    private async Task<string?> ResolveCommitAsync(
        string repositoryPath,
        string revision,
        CancellationToken cancellationToken)
    {
        try
        {
            var output = await git.RunAsync(
                repositoryPath,
                ["rev-parse", "--verify", "--quiet", $"{revision}^{{commit}}"],
                cancellationToken);
            return output.Trim();
        }
        catch (GitCommandException exception) when (exception.ExitCode == 1)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<GitFileChange>> GetCommittedChangesAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken) =>
        GitOutputParser.ParseNameStatus(
            await git.RunAsync(
                repositoryPath,
                ["diff", "--name-status", "-z", "--no-renames", "--no-ext-diff", $"{baseCommit}...{laneCommit}", "--"],
                cancellationToken));

    public async Task<IReadOnlyList<GitFileDiff>> GetDiffAsync(
        string workingDirectory,
        string revision,
        CancellationToken cancellationToken) =>
        GitDiffParser.Parse(
            await git.RunAsync(
                workingDirectory,
                [
                    "-c", "core.quotePath=false", "diff", "-U0", "--no-color", "--no-renames", "--no-ext-diff",
                    "--no-textconv", "--src-prefix=a/", "--dst-prefix=b/", revision, "--"
                ],
                cancellationToken));

    public async Task<IReadOnlyList<GitFileChange>> GetUncommittedChangesAsync(string worktreePath, CancellationToken cancellationToken) =>
        GitOutputParser.ParsePorcelainStatus(
            await git.RunAsync(
                worktreePath,
                ["status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames"],
                cancellationToken));

    public async Task<IReadOnlyList<GitCommitSummary>> GetCommitsAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        int limit,
        CancellationToken cancellationToken)
    {
        var separator = GitHistoryParser.FieldSeparator;
        var headers = GitHistoryParser.ParseCommitHeaders(
            await git.RunAsync(
                repositoryPath,
                ["log", "--no-color", $"--max-count={limit}", $"--format=%H{separator}%s{separator}%an{separator}%cI", $"{baseCommit}..{laneCommit}"],
                cancellationToken));

        List<GitCommitSummary> commits = [];
        foreach (var (sha, subject, author, at) in headers)
        {
            var files = GitOutputParser.ParseNameStatus(
                await git.RunAsync(
                    repositoryPath,
                    ["diff-tree", "--no-commit-id", "--name-status", "-r", "-z", "--no-renames", "--root", sha],
                    cancellationToken));
            commits.Add(new GitCommitSummary(sha, subject, author, at, files));
        }

        return commits;
    }

    public async Task<IReadOnlyList<GitStashEntry>> GetStashesAsync(string repositoryPath, CancellationToken cancellationToken)
    {
        var separator = GitHistoryParser.FieldSeparator;
        var headers = GitHistoryParser.ParseStashHeaders(
            await git.RunAsync(repositoryPath, ["stash", "list", $"--format=%gd{separator}%H{separator}%gs{separator}%cI"], cancellationToken));

        List<GitStashEntry> stashes = [];
        foreach (var (reference, sha, branch, message, at) in headers)
        {
            var files = GitOutputParser.ParseNameStatus(
                await git.RunAsync(
                    repositoryPath,
                    ["stash", "show", "--include-untracked", "--name-status", "-z", "--no-renames", sha],
                    cancellationToken));
            stashes.Add(new GitStashEntry(reference, sha, branch, message, at, files));
        }

        return stashes;
    }

    public async Task<string> GetMergeBaseAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken) =>
        (await git.RunAsync(repositoryPath, ["merge-base", baseCommit, laneCommit], cancellationToken)).Trim();

    public async Task<string?> ReadFileAtCommitAsync(
        string repositoryPath,
        string commit,
        string path,
        CancellationToken cancellationToken)
    {
        try
        {
            return await git.RunAsync(repositoryPath, ["show", $"{commit}:{path}"], cancellationToken);
        }
        catch (GitCommandException exception) when (IsMissingCommitPath(exception.StandardError, path))
        {
            return null;
        }
    }

    private static bool IsMissingCommitPath(string standardError, string path) =>
        standardError.Contains($"path '{path}' does not exist in", StringComparison.Ordinal)
        || standardError.Contains($"path '{path}' exists on disk, but not in", StringComparison.Ordinal);

    private static bool IsNotWorktree(string standardError) =>
        standardError.Contains("not a git repository", StringComparison.OrdinalIgnoreCase)
        || standardError.Contains("must be run in a work tree", StringComparison.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<string>?> GetCommitParentsAsync(
        string repositoryPath,
        string commit,
        CancellationToken cancellationToken)
    {
        if (await ResolveCommitAsync(repositoryPath, commit, cancellationToken) is not { } resolved)
        {
            return null;
        }

        var output = await git.RunAsync(
            repositoryPath,
            ["rev-list", "--parents", "--max-count=1", resolved, "--"],
            cancellationToken);
        var shas = output.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return shas.Length > 0 && string.Equals(shas[0], resolved, StringComparison.OrdinalIgnoreCase) ? [.. shas.Skip(1)] : null;
    }

    public async Task<string?> FindBranchForkAsync(string repositoryPath, string branch, CancellationToken cancellationToken)
    {
        var reflog = await git.RunAsync(
            repositoryPath,
            ["reflog", "show", "--format=%H%x00%gs", $"refs/heads/{branch}", "--"],
            cancellationToken);
        var firstEntry = reflog.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        var fields = firstEntry?.Split('\0', 2);
        return fields is [var commit, var action] && action.StartsWith("branch: Created from ", StringComparison.Ordinal)
            ? commit
            : null;
    }

    public async Task<IReadOnlyList<string>> GetRevertedCommitsAsync(
        string repositoryPath,
        string fork,
        string baseCommit,
        CancellationToken cancellationToken)
    {
        var output = await git.RunAsync(
            repositoryPath,
            ["log", "--first-parent", "--format=%H%x00%B%x1e", "--grep=^This reverts commit ", $"{fork}..{baseCommit}", "--"],
            cancellationToken);

        const string prefix = "This reverts commit ";
        HashSet<string> reverted = new(StringComparer.Ordinal);
        foreach (var entry in output.Split('\x1e', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var fields = entry.Split('\0', 2);
            if (fields is not [var commit, var body] || reverted.Contains(commit))
            {
                continue;
            }

            foreach (var line in body.Split('\n').Where(line => line.StartsWith(prefix, StringComparison.Ordinal)))
            {
                var target = line[prefix.Length..].Split([' ', '.', ','], 2)[0];
                if (target.Length is 40 or 64 && target.All(char.IsAsciiHexDigit))
                {
                    reverted.Add(target);
                }
            }
        }

        return [.. reverted];
    }

    public async Task<(int Behind, int Ahead)> CountDivergenceAsync(
        string repositoryPath,
        string baseCommit,
        string laneCommit,
        CancellationToken cancellationToken) =>
        GitOutputParser.ParseLeftRightCount(
            await git.RunAsync(
                repositoryPath,
                ["rev-list", "--left-right", "--count", $"{baseCommit}...{laneCommit}"],
                cancellationToken));
}
