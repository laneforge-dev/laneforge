namespace Laneforge.Git.Transactions;

[SingletonService]
internal sealed partial class GitStepCommands(GitServices services, ILogger<GitStepCommands> logger)
{
    private static readonly string[] CountCommits = ["rev-list", "--count", "HEAD"];

    private static readonly string[] HeadSubject = ["log", "-1", "--format=%s"];

    private static readonly string[] TopStash = ["stash", "list", "-1", GitArguments.StashFormat];

    public GitContext Context(string path) => new(services, path, null, false);

    public Task RunAsync(GitContext context, GitCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        context.ExecuteAsync(command, arguments, cancellationToken);

    public Task<string?> RevParseAsync(GitContext context, string reference, CancellationToken cancellationToken) =>
        GitRevisions.ResolveAsync(context, reference, cancellationToken);

    public Task<IReadOnlyList<string>> ParentsAsync(GitContext context, string commit, CancellationToken cancellationToken) =>
        GitRevisions.ParentsAsync(context, commit, cancellationToken);

    public Task<int> CountCommitsAsync(GitContext context, CancellationToken cancellationToken) =>
        context.ReadAsync<CountParser, int>(GitCommand.RevList, CountCommits, GitExitCodes.ZeroOrOneTwentyEight, cancellationToken);

    public async Task<bool> HeadSubjectIsAsync(GitContext context, string message, CancellationToken cancellationToken)
    {
        var subject = await context.ReadAsync<SingleLineParser, string?>(GitCommand.Log, HeadSubject, cancellationToken);
        return string.Equals(subject, SubjectOf(message), StringComparison.Ordinal);
    }

    public async Task<StashHeader?> TopStashAsync(GitContext context, CancellationToken cancellationToken)
    {
        var stashes = await context.ReadAsync<StashListParser, IReadOnlyList<StashHeader>>(GitCommand.StashList, TopStash, cancellationToken);
        return stashes.Count > 0 ? stashes[0] : null;
    }

    public async Task<GitWorktree?> FindWorktreeAsync(GitContext context, string path, CancellationToken cancellationToken)
    {
        var worktrees = await context.ReadAsync<WorktreeListParser, IReadOnlyList<GitWorktree>>(GitCommand.WorktreeList, GitArguments.WorktreeList, cancellationToken);
        foreach (var worktree in worktrees)
        {
            if (services.PathRules.AreSame(worktree.Path, path))
            {
                return worktree;
            }
        }

        return null;
    }

    public GitUndoBlockedException UndoBlocked(GitJournalEntry entry, GitBlockReason reason, string explanation, ErrorValues? values = null)
    {
        LogUndoBlocked(entry.Command, explanation);
        Undone(entry, "blocked");
        return new GitUndoBlockedException(entry, reason, explanation, values);
    }

    public GitFinalizeBlockedException FinalizeBlocked(GitJournalEntry entry, GitBlockReason reason, string explanation, ErrorValues? values = null)
    {
        LogFinalizeBlocked(entry.Command, explanation);
        Finalized(entry, "blocked");
        return new GitFinalizeBlockedException(entry, reason, explanation, values);
    }

    public void Undone(GitJournalEntry entry, string outcome) =>
        GitMetrics.UndoSteps.Add(
            1,
            new KeyValuePair<string, object?>("command", entry.Command.ToText()),
            new KeyValuePair<string, object?>("outcome", outcome));

    public void Finalized(GitJournalEntry entry, string outcome) =>
        GitMetrics.FinalizeSteps.Add(
            1,
            new KeyValuePair<string, object?>("command", entry.Command.ToText()),
            new KeyValuePair<string, object?>("outcome", outcome));

    private static string SubjectOf(string message)
    {
        var trimmed = message.Trim();
        var paragraphEnd = trimmed.IndexOf("\n\n", StringComparison.Ordinal);
        var paragraph = paragraphEnd < 0 ? trimmed : trimmed[..paragraphEnd];
        return paragraph.ReplaceLineEndings(" ").Trim();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Undo of git {Command} is blocked: {Reason}")]
    private partial void LogUndoBlocked(GitCommand command, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Finalize of git {Command} is blocked: {Reason}")]
    private partial void LogFinalizeBlocked(GitCommand command, string reason);
}
