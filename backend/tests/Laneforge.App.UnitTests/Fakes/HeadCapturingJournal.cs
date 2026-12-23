using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Transactions;
using Laneforge.Testing.Git;

namespace Laneforge.App.UnitTests.Fakes;

public sealed class HeadCapturingJournal(FakeGit git, string path) : IGitJournal
{
    private readonly FakeGitJournal _inner = new();

    public GitOperationId Operation => _inner.Operation;
    public IReadOnlyList<GitJournalEntry> Entries => _inner.Entries;
    public List<string> HeadsAtRecord { get; } = [];

    public ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        HeadsAtRecord.Add(git.State.Branches[path][git.State.CurrentBranches[path]]);
        return _inner.RecordAsync(entry, cancellationToken);
    }
}
