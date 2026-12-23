namespace Laneforge.Git.Abstraction.Transactions;

public interface IGitJournal
{
    GitOperationId Operation { get; }
    ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken);
}
