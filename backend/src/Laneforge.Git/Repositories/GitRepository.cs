namespace Laneforge.Git.Repositories;

internal sealed class GitRepository(GitContext context, GitLocator locator) : IGitRepository
{
    public string Path => context.Path;

    public IGitWorktrees Worktree { get; } = new GitWorktreeCommands(context);

    public IGitBranches Branch { get; } = new GitBranchCommands(context);

    public IGitStash Stash { get; } = new GitStashCommands(context);

    public IGitRemotes Remote { get; } = new GitRemoteCommands(context);

    public async Task<string?> TopLevelAsync(CancellationToken cancellationToken)
    {
        try
        {
            return (await context.Services.Directories.ResolveAsync(context.Path, cancellationToken)).WorktreeRoot;
        }
        catch (NotAGitRepositoryException)
        {
            return null;
        }
    }

    public Task<GitRepositorySummary> SummaryAsync(CancellationToken cancellationToken) =>
        locator.SummaryAsync(context.Path, cancellationToken);

    public Task<GitStatus> StatusAsync(GitStatusOptions options, CancellationToken cancellationToken) =>
        GitStatusReader.ReadAsync(context, options, cancellationToken);

    public async Task<IReadOnlyList<GitFileChange>> ChangesAsync(GitDiffRange range, CancellationToken cancellationToken)
    {
        if (range.Scope == GitDiffScope.Committed)
        {
            return await context.ReadAsync<NameStatusParser, IReadOnlyList<GitFileChange>>(
                GitCommand.Diff,
                ["diff", "--name-status", "-z", "--no-renames", "--no-ext-diff", $"{range.Revision}...{range.HeadRevision}", "--"],
                cancellationToken);
        }

        var status = await context.ReadAsync<StatusParser, StatusParseResult>(GitCommand.Status, GitArguments.Status(false, true), cancellationToken);
        if (string.Equals(range.Revision, "HEAD", StringComparison.Ordinal))
        {
            return status.Files;
        }

        var tracked = await context.ReadAsync<NameStatusParser, IReadOnlyList<GitFileChange>>(
            GitCommand.Diff,
            ["diff", "--name-status", "-z", "--no-renames", "--no-ext-diff", range.Revision, "--"],
            cancellationToken);
        List<GitFileChange> changes = [.. tracked];
        foreach (var path in status.Untracked)
        {
            changes.Add(new GitFileChange(path, GitChangeKind.Added));
        }

        return changes;
    }

    public async Task<IReadOnlyList<GitFileDiff>> DiffAsync(GitDiffRange range, CancellationToken cancellationToken)
    {
        var builder = await GitDiffReader.ReadAsync(context, range, cancellationToken);
        return builder.CompletePublic();
    }

    public Task<IReadOnlyList<GitCommit>> LogAsync(GitLogRange range, CancellationToken cancellationToken) =>
        context.ReadAsync<LogParser, IReadOnlyList<GitCommit>>(GitCommand.Log, GitArguments.Log(range), cancellationToken);

    public Task<GitFileContent?> ShowAsync(string revision, string path, GitShowOptions options, CancellationToken cancellationToken) =>
        GitBlobReader.ShowAsync(context, revision, path, options, cancellationToken);

    public Task<GitFilePair> ShowPairAsync(string baseRevision, string headRevision, string path, GitShowOptions options, CancellationToken cancellationToken) =>
        GitBlobReader.ShowPairAsync(context, baseRevision, headRevision, path, options, cancellationToken);

    public Task<string?> RevParseAsync(string revision, CancellationToken cancellationToken) =>
        GitRevisions.ResolveCommitAsync(context, revision, cancellationToken);

    public async Task<IReadOnlyList<string>?> ParentsAsync(string commit, CancellationToken cancellationToken)
    {
        if (await GitRevisions.ResolveCommitAsync(context, commit, cancellationToken) is not { } resolved)
        {
            return null;
        }

        return await GitRevisions.ParentsAsync(context, resolved, cancellationToken);
    }

    public Task<string?> MergeBaseAsync(string first, string second, CancellationToken cancellationToken) =>
        context.ReadAsync<SingleLineParser, string?>(GitCommand.MergeBase, ["merge-base", first, second], GitExitCodes.ZeroOrOne, cancellationToken);

    public Task<GitDivergence> DivergenceAsync(string baseRevision, string headRevision, CancellationToken cancellationToken) =>
        GitRevisions.DivergenceAsync(context, baseRevision, headRevision, cancellationToken);

    public Task<IReadOnlyList<string>> RevertedCommitsAsync(string fork, string baseRevision, CancellationToken cancellationToken) =>
        context.ReadAsync<RevertedCommitsParser, IReadOnlyList<string>>(
            GitCommand.Log,
            ["log", "--first-parent", "--format=%H%x00%B%x1e", "--grep=^This reverts commit ", $"{fork}..{baseRevision}", "--"],
            cancellationToken);

    public Task<GitCommitted> CommitAsync(GitCommitRequest request, CancellationToken cancellationToken) =>
        GitChangeOperations.CommitAsync(context, request, cancellationToken);

    public Task RestoreAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken) =>
        GitChangeOperations.RestoreAsync(context, paths, cancellationToken);

    public Task<GitMergePreflight> PreflightMergeAsync(string target, CancellationToken cancellationToken) =>
        GitMergeOperations.PreflightAsync(context, target, cancellationToken);

    public Task<GitMergeResult> MergeAsync(GitMergeRequest request, CancellationToken cancellationToken) =>
        GitMergeOperations.MergeAsync(context, request, cancellationToken);

    public Task<GitMergeResult> PullAsync(CancellationToken cancellationToken) =>
        GitMergeOperations.PullAsync(context, cancellationToken);

    public Task AbortAsync(CancellationToken cancellationToken) =>
        GitMergeOperations.AbortAsync(context, cancellationToken);

    public Task<GitLocalMergeCheck> CheckLocalMergeAsync(string baseBranch, string branch, CancellationToken cancellationToken) =>
        GitMergeOperations.CheckLocalMergeAsync(context, baseBranch, branch, cancellationToken);

    public Task PushAsync(GitPushRequest request, CancellationToken cancellationToken) =>
        GitPushOperations.PushAsync(context, request, cancellationToken);

    public Task PushDeleteAsync(string remote, string branch, CancellationToken cancellationToken) =>
        GitPushOperations.PushDeleteAsync(context, remote, branch, cancellationToken);
}
