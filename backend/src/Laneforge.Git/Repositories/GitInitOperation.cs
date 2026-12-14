namespace Laneforge.Git.Repositories;

internal static class GitInitOperation
{
    public static async Task<GitInitResult> InitAsync(GitContext context, string initialCommitMessage, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(context.Path))
        {
            throw new RepositoryFolderNotFoundException(context.Path);
        }

        var gitDirectory = Path.Combine(context.Path, ".git");
        if (Directory.Exists(gitDirectory) || File.Exists(gitDirectory) || await IsInsideRepositoryAsync(context, cancellationToken))
        {
            throw new RepositoryAlreadyGitException(context.Path);
        }

        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.Init, context.Path, ["init", "--quiet"]),
            new InitUndo(context.Path, gitDirectory, initialCommitMessage),
            null,
            cancellationToken);
        context.Services.Directories.Forget(context.Path);
        var covered = context.CoveredByParent();
        await covered.ExecuteAsync(GitCommand.Add, ["add", "--all"], cancellationToken);
        using var message = GitInput.Text(context.Services.BufferPool, initialCommitMessage);
        await covered.ExecuteAsync(
            GitInvocation.Of(GitCommand.Commit, context.Path, ["commit", "--quiet", "--allow-empty", "--cleanup=strip", "--file=-"]).WithInput(message.Written),
            null,
            null,
            cancellationToken);
        return new GitInitResult(
            context.Path,
            await GitRevisions.CurrentBranchAsync(context, cancellationToken) ?? string.Empty,
            await GitRevisions.HeadAsync(context, cancellationToken) ?? string.Empty);
    }

    private static async Task<bool> IsInsideRepositoryAsync(GitContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.Services.Directories.ResolveAsync(context.Path, cancellationToken);
            return true;
        }
        catch (NotAGitRepositoryException)
        {
            return false;
        }
    }
}
