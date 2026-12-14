using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Repositories;
using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Models.Installation;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Models.Transactions;
using Laneforge.Testing.Git;

namespace Laneforge.App.IntegrationTests.Support;

internal sealed class ControlledGit(FakeGit inner) : IGit
{
    public Func<GitJournalEntry, Exception?>? UndoFailure { get; set; }

    public Func<GitJournalEntry, Exception?>? FinalizeFailure { get; set; }

    public FakeGit Inner { get; } = inner;

    public Task<GitInstallation> InspectAsync(CancellationToken cancellationToken) => Inner.InspectAsync(cancellationToken);

    public Task<GitRepositoryLocation> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken) =>
        Inner.LocateAsync(path, baseBranch, cancellationToken);

    public IGitRepository In(string path) => Inner.In(path);

    public IGitTransaction BeginTransaction(IGitJournal journal) => Inner.BeginTransaction(journal);

    public Task UndoAsync(GitJournalEntry entry, CancellationToken cancellationToken) =>
        UndoFailure?.Invoke(entry) is { } failure ? Task.FromException(failure) : Inner.UndoAsync(entry, cancellationToken);

    public Task FinalizeAsync(GitJournalEntry entry, CancellationToken cancellationToken) =>
        FinalizeFailure?.Invoke(entry) is { } failure ? Task.FromException(failure) : Inner.FinalizeAsync(entry, cancellationToken);
}
