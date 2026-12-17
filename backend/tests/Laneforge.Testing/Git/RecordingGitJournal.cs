using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.Testing.Git;

public class RecordingGitJournal : IGitJournal
{
    private readonly List<GitJournalEntry> _entries = [];

    public GitOperationId Operation { get; } = new(Guid.NewGuid());

    public IReadOnlyList<GitJournalEntry> Entries
    {
        get
        {
            lock (_entries)
            {
                return [.. _entries];
            }
        }
    }

    public IReadOnlyList<GitJournalEntry> UndoEntries => [.. Entries.Where(entry => entry.Phase == GitJournalPhase.Undo)];

    public IReadOnlyList<GitJournalEntry> FinalizeEntries => [.. Entries.Where(entry => entry.Phase == GitJournalPhase.Finalize)];

    public virtual ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        Add(entry);
        return ValueTask.CompletedTask;
    }

    protected int Count
    {
        get
        {
            lock (_entries)
            {
                return _entries.Count;
            }
        }
    }

    protected void Add(GitJournalEntry entry)
    {
        lock (_entries)
        {
            _entries.Add(entry);
        }
    }
}
