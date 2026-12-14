using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Abstraction.Startup;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Startup;

namespace Laneforge.App.IntegrationTests.Startup;

internal abstract class RecordingRecovery(StartupLog log, ILaneforgeStore store, LaneforgeConnectionPool pool, AppStartupGate gate) : IStartupRecovery
{
    public abstract StartupRecoveryStage Stage { get; }

    public Task RecoverAsync(CancellationToken cancellationToken)
    {
        var connection = pool.Rent();
        try
        {
            var openOperations = connection.ReadInt64("SELECT count(*) FROM operations;");
            log.Steps.Add($"{Stage} installation={store.Installation.Count()} operations={openOperations} gate={gate.WaitAsync(CancellationToken.None).IsCompleted}");
        }
        finally
        {
            pool.Return(connection);
        }

        return Task.CompletedTask;
    }
}
