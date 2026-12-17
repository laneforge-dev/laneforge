namespace Laneforge.Git.Transactions;

internal sealed class GitTransaction(GitServices services, GitLocator locator, IGitJournal journal) : IGitTransaction
{
    public GitOperationId Operation => journal.Operation;

    public IGitRepository In(string path) =>
        new GitRepository(new GitContext(services, path, this, false), locator);

    public Task<GitInitResult> InitAsync(string path, string initialCommitMessage, CancellationToken cancellationToken) =>
        GitInitOperation.InitAsync(new GitContext(services, path, this, false), initialCommitMessage, cancellationToken);

    public ValueTask RecordAsync(GitCommand command, GitJournalPhase phase, GitJournalPayload payload, CancellationToken cancellationToken) =>
        journal.RecordAsync(GitJournalEntries.Create(command, phase, payload), cancellationToken);
}
