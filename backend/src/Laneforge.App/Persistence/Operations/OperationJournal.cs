using Laneforge.App.Persistence.Connections;
using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.App.Persistence.Operations;

internal sealed class OperationJournal(OperationStore store, LaneforgeConnection connection, ActiveOperations active, TimeProvider time)
    : IGitJournal
{
    private readonly List<GitJournalEntry> _finalizers = [];
    private int _ordinal;

    public GitOperationId Operation { get; } = new(Guid.CreateVersion7(time.GetUtcNow()));

    public bool Started { get; private set; }

    public IReadOnlyList<GitJournalEntry> Finalizers => _finalizers;

    public ValueTask RecordAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        if (entry.Phase == GitJournalPhase.Finalize)
        {
            _finalizers.Add(entry);
            return ValueTask.CompletedTask;
        }

        var now = time.GetUtcNow();
        if (!Started)
        {
            store.Begin(connection, new OperationRecord { Id = Operation.Value, State = OperationState.Preparing, CreatedAt = now, UpdatedAt = now });
            active.Add(Operation.Value);
            Started = true;
        }

        store.AppendUndo(connection, Operation.Value, ++_ordinal, entry, now);
        return ValueTask.CompletedTask;
    }
}
