namespace Laneforge.Git.Repositories;

[SingletonService(typeof(IGit))]
internal sealed class Git(GitServices services, GitLocator locator, GitUndoer undoer, GitFinalizer finalizer, GitReadinessCheck readiness) : IGit
{
    public Task<GitInstallation> InspectAsync(CancellationToken cancellationToken) =>
        readiness.InspectAsync(cancellationToken);

    public Task<GitRepositoryLocation> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken) =>
        locator.LocateAsync(path, baseBranch, cancellationToken);

    public IGitRepository In(string path) =>
        new GitRepository(new GitContext(services, path, null, false), locator);

    public IGitTransaction BeginTransaction(IGitJournal journal) =>
        new GitTransaction(services, locator, journal);

    public Task UndoAsync(GitJournalEntry entry, CancellationToken cancellationToken) =>
        undoer.UndoAsync(entry, cancellationToken);

    public Task FinalizeAsync(GitJournalEntry entry, CancellationToken cancellationToken) =>
        finalizer.FinalizeAsync(entry, cancellationToken);
}
