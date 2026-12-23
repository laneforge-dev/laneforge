namespace Laneforge.Git.Repositories;

internal static class GitPushOperations
{
    public static async Task PushAsync(GitContext context, GitPushRequest request, CancellationToken cancellationToken)
    {
        if (request.Branches.Count == 0)
        {
            return;
        }

        if (context.Transaction is not null)
        {
            throw new GitCommandNotTransactionalException(GitCommand.Push);
        }

        using var lease = await context.LockAsync(cancellationToken);
        await EnsureRemoteAsync(context, request.Remote, cancellationToken);
        List<string> arguments = ["push", "--porcelain"];
        if (request.SetUpstream)
        {
            arguments.Add("--set-upstream");
        }

        if (request.Atomic)
        {
            arguments.Add("--atomic");
        }

        arguments.Add(request.Remote);
        arguments.AddRange(request.Branches);
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.Push, context.Path, arguments).Against(new GitRemoteTarget(request.Remote, request.Branches[0])),
            null,
            null,
            cancellationToken);
    }

    public static async Task PushDeleteAsync(GitContext context, string remote, string branch, CancellationToken cancellationToken)
    {
        if (context.Transaction is not null)
        {
            throw new GitCommandNotTransactionalException(GitCommand.PushDelete);
        }

        using var lease = await context.LockAsync(cancellationToken);
        await EnsureRemoteAsync(context, remote, cancellationToken);
        var invocation = GitInvocation.Of(GitCommand.PushDelete, context.Path, ["push", remote, "--delete", branch])
            .Against(new GitRemoteTarget(remote, branch))
            .Accepting(GitExitCodes.ZeroOrOne);
        using var output = await context.RunAsync(invocation, null, null, cancellationToken);
        if (output.ExitCode == 0 || output.StandardError.Contains("remote ref does not exist", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw GitErrors.Classify(invocation, GitErrors.KindOf(GitCommand.PushDelete, output.StandardError), output.ExitCode, output.StandardError, output.TimedOut);
    }

    private static async Task EnsureRemoteAsync(GitContext context, string remote, CancellationToken cancellationToken)
    {
        if (await GitRemoteCommands.UrlAsync(context, remote, cancellationToken) is null)
        {
            throw new GitRemoteMissingException(remote);
        }
    }
}
