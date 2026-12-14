using Laneforge.App.Persistence.Connections;
using Laneforge.Git.Models.Transactions;
using SQLite.Framework;

namespace Laneforge.App.Persistence.Operations;

[SingletonService]
internal sealed class OperationStore
{
    public void Begin(LaneforgeConnection connection, OperationRecord operation)
    {
        connection.SetDurable(true);
        try
        {
            connection.Table<OperationRecord>().Add(operation);
        }
        finally
        {
            connection.SetDurable(false);
        }
    }

    public void AppendUndo(LaneforgeConnection connection, Guid operationId, int ordinal, GitJournalEntry entry, DateTimeOffset now)
    {
        connection.SetDurable(true);
        try
        {
            connection.Table<OperationStepRecord>().Add(new OperationStepRecord
            {
                OperationId = operationId,
                Ordinal = ordinal,
                Phase = GitJournalPhase.Undo,
                Command = entry.Command,
                Payload = entry.Payload,
                CreatedAt = now
            });
        }
        finally
        {
            connection.SetDurable(false);
        }
    }

    public void MarkCommitted(LaneforgeConnection connection, Guid operationId, IReadOnlyList<GitJournalEntry> finalizers, DateTimeOffset now)
    {
        var id = new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(operationId) };
        connection.Execute(
            "UPDATE operations SET state = 'committed', updated_at = @now WHERE id = @id;",
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(now) },
            id);
        connection.Execute(
            "DELETE FROM operation_steps WHERE operation_id = @id AND phase = 'undo';",
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(operationId) });
        var steps = connection.Table<OperationStepRecord>();
        for (var i = 0; i < finalizers.Count; i++)
        {
            steps.Add(new OperationStepRecord
            {
                OperationId = operationId,
                Ordinal = i + 1,
                Phase = GitJournalPhase.Finalize,
                Command = finalizers[i].Command,
                Payload = finalizers[i].Payload,
                CreatedAt = now
            });
        }
    }

    public IReadOnlyList<OperationRecord> ListOpen(LaneforgeConnection connection) =>
        connection.Table<OperationRecord>().OrderBy(operation => operation.CreatedAt).ToList();

    public OperationRecord? Find(LaneforgeConnection connection, Guid operationId) =>
        connection.Table<OperationRecord>().FirstOrDefault(operation => operation.Id == operationId);

    public IReadOnlyList<OperationStepRecord> Steps(LaneforgeConnection connection, Guid operationId, GitJournalPhase phase) =>
        connection.Table<OperationStepRecord>()
            .Where(step => step.OperationId == operationId && step.Phase == phase)
            .OrderBy(step => step.Ordinal)
            .ToList();

    public void DeleteStep(LaneforgeConnection connection, long stepId) =>
        connection.Execute(
            "DELETE FROM operation_steps WHERE id = @id;",
            new SQLiteParameter { Name = "@id", Value = stepId });

    public void Delete(LaneforgeConnection connection, Guid operationId) =>
        connection.Execute(
            "DELETE FROM operations WHERE id = @id;",
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(operationId) });

    public void RecordFailure(LaneforgeConnection connection, Guid operationId, string error, DateTimeOffset now) =>
        connection.Execute(
            "UPDATE operations SET attempts = attempts + 1, last_error = @error, updated_at = @now WHERE id = @id;",
            new SQLiteParameter { Name = "@error", Value = error },
            new SQLiteParameter { Name = "@now", Value = SqliteValues.FromTimestamp(now) },
            new SQLiteParameter { Name = "@id", Value = SqliteValues.FromGuid(operationId) });
}
