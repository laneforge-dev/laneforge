namespace Laneforge.Git.Repositories;

internal sealed class GitStashCommands(GitContext context) : IGitStash
{
    private static readonly string[] Top = ["stash", "list", "-1", "--format=%H"];

    public async Task<IReadOnlyList<GitStashEntry>> ListAsync(bool includeFiles, CancellationToken cancellationToken)
    {
        var headers = await context.ReadAsync<StashListParser, IReadOnlyList<StashHeader>>(GitCommand.StashList, ["stash", "list", GitArguments.StashFormat], cancellationToken);
        var entries = new GitStashEntry[headers.Count];
        for (var index = 0; index < headers.Count; index++)
        {
            var header = headers[index];
            IReadOnlyList<GitFileChange> files = includeFiles ? await FilesAsync(header.Commit, cancellationToken) : [];
            entries[index] = new GitStashEntry(header.Reference, header.Commit, header.Branch, header.Message, header.CreatedAt, files);
        }

        return entries;
    }

    public Task<IReadOnlyList<GitFileChange>> FilesAsync(string stashCommit, CancellationToken cancellationToken) =>
        context.ReadAsync<NameStatusParser, IReadOnlyList<GitFileChange>>(
            GitCommand.StashShow,
            ["stash", "show", "--include-untracked", "--name-status", "-z", "--no-renames", stashCommit],
            cancellationToken);

    public async Task PushAsync(string message, CancellationToken cancellationToken)
    {
        using var lease = await context.LockAsync(cancellationToken);
        var previousTop = await context.ReadAsync<SingleLineParser, string?>(GitCommand.StashList, Top, cancellationToken);
        await context.ExecuteAsync(
            GitInvocation.Of(GitCommand.StashPush, context.Path, ["stash", "push", "--quiet", "--include-untracked", "-m", message, "--", "."]),
            new StashPushUndo(context.Path, message, previousTop),
            null,
            cancellationToken);
    }
}
