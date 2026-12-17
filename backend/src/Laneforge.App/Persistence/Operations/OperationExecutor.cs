using Laneforge.App.Persistence.Connections;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.App.Persistence.Operations;

[SingletonService]
internal sealed partial class OperationExecutor(
    LaneforgeConnectionPool pool,
    OperationStore store,
    IGit git,
    TimeProvider time,
    ILogger<OperationExecutor> logger)
{
    public async Task RollBackAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var connection = pool.Rent();
        try
        {
            var steps = store.Steps(connection, operationId, GitJournalPhase.Undo);
            for (var i = steps.Count - 1; i >= 0; i--)
            {
                await git.UndoAsync(new GitJournalEntry(steps[i].Command, steps[i].Phase, steps[i].Payload), cancellationToken);
                store.DeleteStep(connection, steps[i].Id);
            }

            store.Delete(connection, operationId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            store.RecordFailure(connection, operationId, exception.Message, time.GetUtcNow());
            LogStepBlocked(operationId, GitJournalPhase.Undo, exception);
            throw;
        }
        finally
        {
            pool.Return(connection);
        }
    }

    public async Task FinishAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var connection = pool.Rent();
        try
        {
            var steps = store.Steps(connection, operationId, GitJournalPhase.Finalize);
            for (var i = 0; i < steps.Count; i++)
            {
                await git.FinalizeAsync(new GitJournalEntry(steps[i].Command, steps[i].Phase, steps[i].Payload), cancellationToken);
                store.DeleteStep(connection, steps[i].Id);
            }

            store.Delete(connection, operationId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            store.RecordFailure(connection, operationId, exception.Message, time.GetUtcNow());
            LogStepBlocked(operationId, GitJournalPhase.Finalize, exception);
            throw;
        }
        finally
        {
            pool.Return(connection);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Operation {OperationId} stopped at a {Phase} step; the step stays for a later retry")]
    private partial void LogStepBlocked(Guid operationId, GitJournalPhase phase, Exception exception);
}
