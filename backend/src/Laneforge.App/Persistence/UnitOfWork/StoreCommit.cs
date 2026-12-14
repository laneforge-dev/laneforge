using Laneforge.App.Persistence.Connections;
using Laneforge.App.Persistence.Operations;
using Laneforge.App.Persistence.Store;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.App.Persistence.UnitOfWork;

internal static class StoreCommit
{
    public static void Run(
        LaneforgeConnection connection,
        StoreChanges changes,
        OperationStore operations,
        Guid? operationId,
        IReadOnlyList<GitJournalEntry> finalizers,
        DateTimeOffset now)
    {
        if (changes.Count == 0 && operationId is null)
        {
            return;
        }

        var durable = operationId is not null;
        if (durable)
        {
            connection.SetDurable(true);
        }

        try
        {
            using var transaction = connection.BeginImmediate();
            connection.Execute("PRAGMA defer_foreign_keys = ON;");
            changes.ApplyAll();
            if (operationId is { } id)
            {
                operations.MarkCommitted(connection, id, finalizers, now);
            }

            transaction.Commit();
            changes.Clear();
        }
        finally
        {
            if (durable)
            {
                connection.SetDurable(false);
            }
        }
    }
}
