using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.Testing.Git;

public sealed class FakeGitJournal : IGitJournal
{
    private readonly List<GitJournalEntry> _entries = [];

    public GitOperationId Operation { get; } = new(Guid.NewGuid());
    public IReadOnlyList<GitJournalEntry> Entries => _entries;

    public ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        lock (_entries)
        {
            _entries.Add(entry);
        }

        return ValueTask.CompletedTask;
    }
}
