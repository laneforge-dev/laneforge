namespace Laneforge.Core.Git;

[SingletonService(typeof(IGitWorkspace))]
internal sealed class GitWorkspace(IGitCommandRunner git, IPathRules pathRules) : IGitWorkspace
{
    private const char Nul = '\0';

    private static readonly IReadOnlyDictionary<string, string> NonInteractive = new Dictionary<string, string>
    {
        ["GIT_EDITOR"] = "true",
        ["GIT_SEQUENCE_EDITOR"] = "true",
        ["GIT_MERGE_AUTOEDIT"] = "no",
        ["GIT_LITERAL_PATHSPECS"] = "1"
    };

    public async Task<GitWorkspaceStatus> GetStatusAsync(
        string worktreePath,
        string baseBranch,
        CancellationToken cancellationToken)
    {
        var branch = await TrimmedOutputAsync(worktreePath, ["branch", "--show-current"], cancellationToken);
        var (behindBase, aheadOfBase) = await CountAsync(worktreePath, $"{baseBranch}...HEAD", cancellationToken);
        var upstream = await UpstreamAsync(worktreePath, cancellationToken);
        var (behindUpstream, aheadOfUpstream) = upstream is null
            ? (0, 0)
            : await CountAsync(worktreePath, "@{upstream}...HEAD", cancellationToken);
        var origin = await TrimmedOutputAsync(worktreePath, ["remote", "get-url", "origin"], cancellationToken);
        var status = await ExecuteAsync(
            worktreePath,
            ["status", "--porcelain=v1", "-z", "--untracked-files=all", "--no-renames"],
            cancellationToken);
        var uncommitted = status.Succeeded ? GitOutputParser.ParsePorcelainStatus(status.StandardOutput) : [];
        var operation = await OperationAsync(worktreePath, cancellationToken);
        var conflicted = operation == GitOperationKind.None ? [] : await ConflictedFilesAsync(worktreePath, cancellationToken);
        var log = await ExecuteAsync(
            worktreePath,
            ["log", "--no-merges", "--reverse", "--format=%s", $"{baseBranch}..HEAD"],
            cancellationToken);
        IReadOnlyList<string> subjects = log.Succeeded
            ? [.. log.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]
            : [];

        return new GitWorkspaceStatus(
            branch,
            aheadOfBase,
            behindBase,
            upstream,
            aheadOfUpstream,
            behindUpstream,
            origin,
            uncommitted,
            operation,
            conflicted,
            conflicted.Any(path => HasConflictMarkers(worktreePath, path)),
            subjects);
    }

    public async Task<GitOperationResult> CommitAsync(
        string worktreePath,
        string message,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken)
    {
        if (paths.Count == 0)
        {
            return GitOperationResult.Failed("Select at least one file to commit.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return GitOperationResult.Failed("Enter a commit message.");
        }

        if (!AreInside(worktreePath, paths))
        {
            return GitOperationResult.Failed("Every file must be inside the lane's worktree.");
        }

        if (await OperationAsync(worktreePath, cancellationToken) != GitOperationKind.None)
        {
            return GitOperationResult.Failed("Finish or abort the merge in progress first.");
        }

        using var pathspec = TemporaryFile.Create(string.Join(Nul, paths));
        using var messageFile = TemporaryFile.Create(message.Trim() + "\n");
        var add = await ExecuteAsync(
            worktreePath,
            ["add", "--all", $"--pathspec-from-file={pathspec.Path}", "--pathspec-file-nul"],
            cancellationToken);
        if (!add.Succeeded)
        {
            return GitOperationResult.Failed(add.CombinedOutput);
        }

        var commit = await ExecuteAsync(
            worktreePath,
            ["commit", $"--file={messageFile.Path}", $"--pathspec-from-file={pathspec.Path}", "--pathspec-file-nul"],
            cancellationToken);
        return commit.Succeeded
            ? GitOperationResult.Succeeded(commit.CombinedOutput)
            : GitOperationResult.Failed(commit.CombinedOutput);
    }

    public async Task<GitOperationResult> DiscardAsync(
        string worktreePath,
        IReadOnlyList<string> paths,
        CancellationToken cancellationToken)
    {
        if (paths.Count == 0)
        {
            return GitOperationResult.Failed("Select at least one file to discard.");
        }

        if (!AreInside(worktreePath, paths))
        {
            return GitOperationResult.Failed("Every file must be inside the lane's worktree.");
        }

        if (await OperationAsync(worktreePath, cancellationToken) != GitOperationKind.None)
        {
            return GitOperationResult.Failed("Finish or abort the merge in progress first.");
        }

        List<string> tracked = [];
        List<string> untracked = [];
        foreach (var path in paths)
        {
            var exists = await ExecuteAsync(worktreePath, ["cat-file", "-e", $"HEAD:{path}"], cancellationToken);
            (exists.Succeeded ? tracked : untracked).Add(path);
        }

        if (tracked.Count > 0)
        {
            using var pathspec = TemporaryFile.Create(string.Join(Nul, tracked));
            var restore = await ExecuteAsync(
                worktreePath,
                ["restore", "--source=HEAD", "--staged", "--worktree", $"--pathspec-from-file={pathspec.Path}", "--pathspec-file-nul"],
                cancellationToken);
            if (!restore.Succeeded)
            {
                return GitOperationResult.Failed(restore.CombinedOutput);
            }
        }

        foreach (var path in untracked)
        {
            await ExecuteAsync(worktreePath, ["rm", "--cached", "--quiet", "--ignore-unmatch", "--", path], cancellationToken);
            var fullPath = Path.GetFullPath(Path.Combine(worktreePath, path));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }

        return GitOperationResult.Succeeded();
    }

    public async Task<GitOperationResult> PushAsync(string worktreePath, string branch, CancellationToken cancellationToken)
    {
        if (await TrimmedOutputAsync(worktreePath, ["remote", "get-url", "origin"], cancellationToken) is null)
        {
            return GitOperationResult.Failed("This repository has no 'origin' remote.");
        }

        IReadOnlyList<string> arguments = await UpstreamAsync(worktreePath, cancellationToken) is null
            ? ["push", "--set-upstream", "origin", branch]
            : ["push"];
        var push = await ExecuteAsync(worktreePath, arguments, cancellationToken);
        return push.Succeeded
            ? GitOperationResult.Succeeded(push.CombinedOutput)
            : GitOperationResult.Failed(push.CombinedOutput);
    }

    public async Task<GitOperationResult> PullAsync(string worktreePath, bool keepConflicts, CancellationToken cancellationToken)
    {
        if (await OperationAsync(worktreePath, cancellationToken) != GitOperationKind.None)
        {
            return GitOperationResult.Failed("Finish or abort the merge in progress first.");
        }

        if (await UpstreamAsync(worktreePath, cancellationToken) is null)
        {
            return GitOperationResult.Failed("This branch has no upstream yet. Push it first.");
        }

        var configured = await TrimmedOutputAsync(worktreePath, ["config", "--get", "pull.rebase"], cancellationToken) is not null
                         || await TrimmedOutputAsync(worktreePath, ["config", "--get", "pull.ff"], cancellationToken) is not null;
        IReadOnlyList<string> arguments = configured ? ["pull"] : ["pull", "--no-rebase"];
        var pull = await ExecuteAsync(worktreePath, arguments, cancellationToken);
        return pull.Succeeded
            ? GitOperationResult.Succeeded(pull.CombinedOutput)
            : await FailedOperationAsync(worktreePath, pull, keepConflicts, cancellationToken);
    }

    public async Task<GitOperationResult> MergeAsync(
        string worktreePath,
        string revision,
        bool keepConflicts,
        CancellationToken cancellationToken)
    {
        if (await OperationAsync(worktreePath, cancellationToken) != GitOperationKind.None)
        {
            return GitOperationResult.Failed("Finish or abort the merge in progress first.");
        }

        var merge = await ExecuteAsync(worktreePath, ["merge", "--no-edit", revision], cancellationToken);
        return merge.Succeeded
            ? GitOperationResult.Succeeded(merge.CombinedOutput)
            : await FailedOperationAsync(worktreePath, merge, keepConflicts, cancellationToken);
    }

    public async Task<GitOperationResult> ContinueAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var operation = await OperationAsync(worktreePath, cancellationToken);
        if (operation == GitOperationKind.None)
        {
            return GitOperationResult.Failed("No merge or rebase is in progress.");
        }

        var conflicted = await ConflictedFilesAsync(worktreePath, cancellationToken);
        var withMarkers = conflicted.Where(path => HasConflictMarkers(worktreePath, path)).ToList();
        if (withMarkers.Count > 0)
        {
            return GitOperationResult.Conflict(
                $"Conflict markers remain in {string.Join(", ", withMarkers)}.",
                conflicted,
                kept: true);
        }

        if (conflicted.Count > 0)
        {
            using var pathspec = TemporaryFile.Create(string.Join(Nul, conflicted));
            var add = await ExecuteAsync(
                worktreePath,
                ["add", "--all", $"--pathspec-from-file={pathspec.Path}", "--pathspec-file-nul"],
                cancellationToken);
            if (!add.Succeeded)
            {
                return GitOperationResult.Failed(add.CombinedOutput);
            }
        }

        IReadOnlyList<string> arguments = operation == GitOperationKind.Merge ? ["merge", "--continue"] : ["rebase", "--continue"];
        var result = await ExecuteAsync(worktreePath, arguments, cancellationToken);
        if (await OperationAsync(worktreePath, cancellationToken) == GitOperationKind.None)
        {
            return result.Succeeded
                ? GitOperationResult.Succeeded(result.CombinedOutput)
                : GitOperationResult.Failed(result.CombinedOutput);
        }

        var remaining = await ConflictedFilesAsync(worktreePath, cancellationToken);
        return remaining.Count > 0
            ? GitOperationResult.Conflict(result.CombinedOutput, remaining, kept: true)
            : GitOperationResult.Failed(result.CombinedOutput);
    }

    public async Task<GitOperationResult> AbortAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var operation = await OperationAsync(worktreePath, cancellationToken);
        if (operation == GitOperationKind.None)
        {
            return GitOperationResult.Succeeded();
        }

        var abort = await AbortOperationAsync(worktreePath, operation, cancellationToken);
        return abort.Succeeded
            ? GitOperationResult.Succeeded(abort.CombinedOutput)
            : GitOperationResult.Failed(abort.CombinedOutput);
    }

    public async Task<string?> FindLocalMergeBlockerAsync(
        string checkoutPath,
        string baseBranch,
        string branch,
        CancellationToken cancellationToken)
    {
        var current = await TrimmedOutputAsync(checkoutPath, ["branch", "--show-current"], cancellationToken);
        if (!string.Equals(current, baseBranch, StringComparison.Ordinal))
        {
            return $"The main checkout is on {(current is null ? "a detached HEAD" : $"'{current}'")}, not '{baseBranch}'. Switch it to '{baseBranch}' first.";
        }

        if (await OperationAsync(checkoutPath, cancellationToken) != GitOperationKind.None)
        {
            return "The main checkout has a merge or rebase in progress.";
        }

        var tracked = await ExecuteAsync(checkoutPath, ["status", "--porcelain", "--untracked-files=no"], cancellationToken);
        if (!tracked.Succeeded || tracked.StandardOutput.Trim().Length > 0)
        {
            return "The main checkout has uncommitted changes. Commit or stash them there first.";
        }

        var (behind, ahead) = await CountAsync(checkoutPath, $"{baseBranch}...{branch}", cancellationToken);
        if (behind > 0)
        {
            return $"The lane is behind '{baseBranch}'. Update it from '{baseBranch}' first.";
        }

        return ahead == 0 ? "The lane has no commits to merge." : null;
    }

    public async Task<GitOperationResult> MergeIntoCheckoutAsync(
        string checkoutPath,
        string baseBranch,
        string branch,
        CancellationToken cancellationToken)
    {
        if (await FindLocalMergeBlockerAsync(checkoutPath, baseBranch, branch, cancellationToken) is { } blocker)
        {
            return GitOperationResult.Failed(blocker);
        }

        var merge = await ExecuteAsync(checkoutPath, ["merge", "--no-ff", "--no-edit", branch], cancellationToken);
        if (merge.Succeeded)
        {
            return GitOperationResult.Succeeded(merge.CombinedOutput);
        }

        var operation = await OperationAsync(checkoutPath, cancellationToken);
        if (operation != GitOperationKind.None)
        {
            await AbortOperationAsync(checkoutPath, operation, cancellationToken);
        }

        return GitOperationResult.Failed(merge.CombinedOutput);
    }

    private async Task<GitOperationResult> FailedOperationAsync(
        string worktreePath,
        GitCommandResult result,
        bool keepConflicts,
        CancellationToken cancellationToken)
    {
        var operation = await OperationAsync(worktreePath, cancellationToken);
        if (operation == GitOperationKind.None)
        {
            return GitOperationResult.Failed(result.CombinedOutput);
        }

        var conflicted = await ConflictedFilesAsync(worktreePath, cancellationToken);
        if (conflicted.Count > 0 && keepConflicts)
        {
            return GitOperationResult.Conflict(result.CombinedOutput, conflicted, kept: true);
        }

        await AbortOperationAsync(worktreePath, operation, cancellationToken);
        return conflicted.Count > 0
            ? GitOperationResult.Conflict(result.CombinedOutput, conflicted, kept: false)
            : GitOperationResult.Failed(result.CombinedOutput);
    }

    private Task<GitCommandResult> AbortOperationAsync(
        string worktreePath,
        GitOperationKind operation,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            worktreePath,
            operation == GitOperationKind.Merge ? ["merge", "--abort"] : ["rebase", "--abort"],
            cancellationToken);

    private async Task<GitOperationKind> OperationAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var result = await ExecuteAsync(
            worktreePath,
            ["rev-parse", "--git-path", "MERGE_HEAD", "--git-path", "rebase-merge", "--git-path", "rebase-apply"],
            cancellationToken);
        if (!result.Succeeded)
        {
            return GitOperationKind.None;
        }

        var paths = result.StandardOutput
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(path => Path.GetFullPath(Path.Combine(worktreePath, path)))
            .ToArray();
        if (paths.Length < 3)
        {
            return GitOperationKind.None;
        }

        if (Directory.Exists(paths[1]) || Directory.Exists(paths[2]))
        {
            return GitOperationKind.Rebase;
        }

        return File.Exists(paths[0]) ? GitOperationKind.Merge : GitOperationKind.None;
    }

    private async Task<IReadOnlyList<string>> ConflictedFilesAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var result = await ExecuteAsync(worktreePath, ["diff", "--name-only", "--diff-filter=U", "-z"], cancellationToken);
        return result.Succeeded
            ? [.. result.StandardOutput.Split(Nul, StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal)]
            : [];
    }

    private static bool HasConflictMarkers(string worktreePath, string path)
    {
        var fullPath = Path.Combine(worktreePath, path);
        if (!File.Exists(fullPath))
        {
            return false;
        }

        try
        {
            return File.ReadLines(fullPath).Any(line =>
                line.StartsWith("<<<<<<<", StringComparison.Ordinal) || line.StartsWith(">>>>>>>", StringComparison.Ordinal));
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private async Task<string?> UpstreamAsync(string worktreePath, CancellationToken cancellationToken) =>
        await TrimmedOutputAsync(
            worktreePath,
            ["rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{upstream}"],
            cancellationToken);

    private async Task<(int Behind, int Ahead)> CountAsync(string worktreePath, string range, CancellationToken cancellationToken)
    {
        var result = await ExecuteAsync(worktreePath, ["rev-list", "--left-right", "--count", range], cancellationToken);
        return result.Succeeded ? GitOutputParser.ParseLeftRightCount(result.StandardOutput) : (0, 0);
    }

    private async Task<string?> TrimmedOutputAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        var result = await ExecuteAsync(workingDirectory, arguments, cancellationToken);
        var output = result.StandardOutput.Trim();
        return result.Succeeded && output.Length > 0 ? output : null;
    }

    private Task<GitCommandResult> ExecuteAsync(
        string workingDirectory,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken) =>
        git.ExecuteAsync(workingDirectory, arguments, NonInteractive, cancellationToken);

    private bool AreInside(string worktreePath, IReadOnlyList<string> paths)
    {
        var root = Path.GetFullPath(worktreePath);
        return paths.All(path =>
            !string.IsNullOrWhiteSpace(path)
            && !Path.IsPathRooted(path)
            && pathRules.IsSameOrUnder(Path.GetFullPath(Path.Combine(root, path)), root));
    }
}
