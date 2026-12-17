namespace Laneforge.Git.Repositories;

internal static class GitPendingRefs
{
    public const string Prefix = "refs/laneforge/pending/";

    public static string For(GitOperationId operation, string branch) => $"{Prefix}{operation}/{branch}";

    public static async Task<string> CreateAsync(GitContext context, GitTransaction transaction, string branch, string commit, CancellationToken cancellationToken)
    {
        var pending = For(transaction.Operation, branch);
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.UpdateRef, context.Path, ["update-ref", pending, commit, ""]),
            new PendingRefUndo(context.Path, pending, commit),
            new PublishBranchFinalize(context.Path, pending, branch, commit),
            cancellationToken);
        return pending;
    }
}
