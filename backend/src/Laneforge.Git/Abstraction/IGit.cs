namespace Laneforge.Git.Abstraction;

public interface IGit
{
    Task<GitInstallation> InspectAsync(CancellationToken cancellationToken);
    Task<GitRepositoryLocation> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken);
    IGitRepository In(string path);
    IGitTransaction BeginTransaction(IGitJournal journal);
    Task UndoAsync(GitJournalEntry entry, CancellationToken cancellationToken);
    Task FinalizeAsync(GitJournalEntry entry, CancellationToken cancellationToken);
}
