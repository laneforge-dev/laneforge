namespace Laneforge.Git.Repositories;

internal static class GitMergeOperations
{
    private static readonly string[] PullConfigArguments = ["config", "--get-regexp", "^pull\\.(rebase|ff)$"];

    private static readonly string[] UpstreamArguments = ["rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{upstream}"];

    public static async Task<GitMergePreflight> PreflightAsync(GitContext context, string target, CancellationToken cancellationToken)
    {
        var theirs = await GitRevisions.ResolveRequiredAsync(context, target, cancellationToken);
        return await PreflightBetweenAsync(context, theirs, "HEAD", cancellationToken);
    }

    public static Task<GitMergePreflight> PreflightBetweenAsync(GitContext context, string theirs, string ours, CancellationToken cancellationToken) =>
        context.ReadAsync<MergeTreeParser, GitMergePreflight>(
            GitCommand.MergeTree,
            ["merge-tree", "--write-tree", "--name-only", "--no-messages", "-z", theirs, ours],
            GitExitCodes.ZeroOrOne,
            cancellationToken);

    public static async Task<GitMergeResult> MergeAsync(GitContext context, GitMergeRequest request, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        await EnsureNoOperationAsync(context, cancellationToken);
        var head = await GitRevisions.HeadAsync(context, cancellationToken);
        var theirs = await GitRevisions.ResolveRequiredAsync(context, request.Revision, cancellationToken);
        if (head is not null && await GitRevisions.IsAncestorOrSameAsync(context, theirs, head, cancellationToken))
        {
            return new GitMergeResult(GitMergeOutcome.UpToDate, [], head);
        }

        var preflight = await PreflightAsync(context, theirs, cancellationToken);
        if (!preflight.IsClean)
        {
            return new GitMergeResult(GitMergeOutcome.Conflicts, preflight.ConflictedFiles, head);
        }

        await RunMergeAsync(context, MergeArguments(request, theirs), new MergeUndo(context.Path, head, theirs), cancellationToken);
        return new GitMergeResult(GitMergeOutcome.Merged, [], await GitRevisions.HeadAsync(context, cancellationToken));
    }

    public static async Task<GitMergeResult> PullAsync(GitContext context, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        await EnsureNoOperationAsync(context, cancellationToken);
        var upstream = await UpstreamAsync(context, cancellationToken)
                       ?? throw new GitUpstreamMissingException(await GitRevisions.CurrentBranchAsync(context, cancellationToken) ?? "HEAD");
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.Fetch, context.Path, ["fetch", "--quiet", upstream.Remote, upstream.Branch]).Against(new GitRemoteTarget(upstream.Remote, upstream.Branch)),
            null,
            null,
            cancellationToken);
        var head = await GitRevisions.HeadAsync(context, cancellationToken);
        var theirs = await GitRevisions.ResolveRequiredAsync(context, upstream.Reference, cancellationToken);
        if (head is not null && await GitRevisions.IsAncestorOrSameAsync(context, theirs, head, cancellationToken))
        {
            return new GitMergeResult(GitMergeOutcome.UpToDate, [], head);
        }

        var preflight = await PreflightAsync(context, theirs, cancellationToken);
        if (!preflight.IsClean)
        {
            return new GitMergeResult(GitMergeOutcome.Conflicts, preflight.ConflictedFiles, head);
        }

        var config = await context.ReadAsync<PullConfigParser, PullConfig>(GitCommand.ConfigGet, PullConfigArguments, GitExitCodes.ZeroOrOne, cancellationToken);
        if (config.Rebase)
        {
            return await RebaseAsync(context, head, theirs, cancellationToken);
        }

        string[] arguments = config.FastForwardOnly ? ["merge", "--ff-only", theirs] : ["merge", "--no-edit", theirs];
        await RunMergeAsync(context, arguments, new MergeUndo(context.Path, head, theirs), cancellationToken);
        return new GitMergeResult(GitMergeOutcome.Merged, [], await GitRevisions.HeadAsync(context, cancellationToken));
    }

    public static async Task AbortAsync(GitContext context, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        switch (await GitStatusReader.OperationAsync(context, cancellationToken))
        {
            case GitOperationKind.Merge:
                await context.ExecuteAsync(GitCommand.MergeAbort, ["merge", "--abort"], cancellationToken);
                break;
            case GitOperationKind.Rebase:
                await context.ExecuteAsync(GitCommand.RebaseAbort, ["rebase", "--abort"], cancellationToken);
                break;
        }
    }

    public static async Task<GitLocalMergeCheck> CheckLocalMergeAsync(GitContext context, string baseBranch, string branch, CancellationToken cancellationToken)
    {
        var status = await context.ReadAsync<StatusParser, StatusParseResult>(GitCommand.Status, GitArguments.Status(true, false), cancellationToken);
        if (!string.Equals(status.Branch, baseBranch, StringComparison.Ordinal))
        {
            return new GitLocalMergeCheck(GitLocalMergeBlocker.CheckoutNotOnBase, 0);
        }

        if (await GitStatusReader.OperationAsync(context, cancellationToken) != GitOperationKind.None)
        {
            return new GitLocalMergeCheck(GitLocalMergeBlocker.OperationInProgress, 0);
        }

        if (status.Files.Count > 0)
        {
            return new GitLocalMergeCheck(GitLocalMergeBlocker.CheckoutDirty, 0);
        }

        var divergence = await GitRevisions.DivergenceAsync(context, baseBranch, branch, cancellationToken);
        if (divergence.Behind > 0)
        {
            return new GitLocalMergeCheck(GitLocalMergeBlocker.BehindBase, divergence.Ahead);
        }

        return divergence.Ahead == 0
            ? new GitLocalMergeCheck(GitLocalMergeBlocker.NothingToMerge, 0)
            : new GitLocalMergeCheck(GitLocalMergeBlocker.None, divergence.Ahead);
    }

    public static async Task EnsureNoOperationAsync(GitContext context, CancellationToken cancellationToken)
    {
        var operation = await GitStatusReader.OperationAsync(context, cancellationToken);
        if (operation != GitOperationKind.None)
        {
            throw new GitOperationInProgressException(context.Path, operation);
        }
    }

    private static async Task<UpstreamRef?> UpstreamAsync(GitContext context, CancellationToken cancellationToken)
    {
        var reference = await context.ReadAsync<SingleLineParser, string?>(
            GitCommand.RevParse,
            UpstreamArguments,
            GitExitCodes.ZeroOrOneTwentyEight,
            cancellationToken);
        var slash = reference?.IndexOf('/', StringComparison.Ordinal) ?? -1;
        return reference is null || slash <= 0
            ? null
            : new UpstreamRef(reference[..slash], reference[(slash + 1)..], reference);
    }

    private static string[] MergeArguments(GitMergeRequest request, string theirs)
    {
        var arguments = new List<string>(6) { "merge", "--no-edit" };
        if (request.Mode == GitMergeMode.NoFastForward)
        {
            arguments.Add("--no-ff");
        }

        if (request.Message is { Length: > 0 } message)
        {
            arguments.Add("-m");
            arguments.Add(message);
        }

        arguments.Add(theirs);
        return [.. arguments];
    }

    private static async Task RunMergeAsync(GitContext context, string[] arguments, MergeUndo undo, CancellationToken cancellationToken)
    {
        try
        {
            await context.ExecuteAsync(GitInvocation.Of(GitCommand.Merge, context.Path, arguments), undo, null, cancellationToken);
        }
        catch (GitCommandException)
        {
            if (await GitStatusReader.OperationAsync(context, cancellationToken) != GitOperationKind.Merge)
            {
                throw;
            }

            var conflicted = await ConflictedAsync(context, cancellationToken);
            await context.ExecuteAsync(GitCommand.MergeAbort, ["merge", "--abort"], cancellationToken);
            throw new GitMergeBlockedException(context.Path, conflicted);
        }
    }

    private static async Task<GitMergeResult> RebaseAsync(GitContext context, string? head, string theirs, CancellationToken cancellationToken)
    {
        try
        {
            await context.ExecuteAsync(GitCommand.Rebase, ["rebase", theirs], cancellationToken);
            return new GitMergeResult(GitMergeOutcome.Merged, [], await GitRevisions.HeadAsync(context, cancellationToken));
        }
        catch (GitCommandException)
        {
            if (await GitStatusReader.OperationAsync(context, cancellationToken) != GitOperationKind.Rebase)
            {
                throw;
            }

            var conflicted = await ConflictedAsync(context, cancellationToken);
            await context.ExecuteAsync(GitCommand.RebaseAbort, ["rebase", "--abort"], cancellationToken);
            return new GitMergeResult(GitMergeOutcome.Conflicts, conflicted, head);
        }
    }

    private static async Task<IReadOnlyList<string>> ConflictedAsync(GitContext context, CancellationToken cancellationToken) =>
        (await context.ReadAsync<StatusParser, StatusParseResult>(GitCommand.Status, GitArguments.Status(false, false), cancellationToken)).Conflicted;
}
