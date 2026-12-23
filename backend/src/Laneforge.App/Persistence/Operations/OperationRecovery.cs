using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Metrics;
using Laneforge.App.Persistence.Connections;

namespace Laneforge.App.Persistence.Operations;

[ScopedService]
internal sealed partial class OperationRecovery(
    LaneforgeConnectionPool pool,
    OperationStore store,
    OperationExecutor executor,
    ActiveOperations active,
    ILogger<OperationRecovery> logger) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<OperationRecord> open;
        var connection = pool.Rent();
        try
        {
            open = store.ListOpen(connection);
        }
        finally
        {
            pool.Return(connection);
        }

        foreach (var operation in open)
        {
            if (active.Contains(operation.Id))
            {
                continue;
            }

            try
            {
                if (operation.State == OperationState.Committed)
                {
                    await executor.FinishAsync(operation.Id, cancellationToken);
                }
                else
                {
                    await executor.RollBackAsync(operation.Id, cancellationToken);
                }

                AppMetrics.RecordRecovery(operation.State, succeeded: true);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                AppMetrics.RecordRecovery(operation.State, succeeded: false);
                LogRecoveryFailed(operation.Id, operation.State, exception);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Recovery of operation {OperationId} in state {State} failed; it stays open")]
    private partial void LogRecoveryFailed(Guid operationId, OperationState state, Exception exception);
}
