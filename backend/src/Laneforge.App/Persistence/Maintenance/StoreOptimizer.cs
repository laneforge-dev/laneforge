using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Persistence.Connections;

namespace Laneforge.App.Persistence.Maintenance;

internal sealed class StoreOptimizer(LaneforgeConnectionPool connections) : IJobService
{
    public Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = connections.Rent();
        try
        {
            connection.Execute("PRAGMA analysis_limit = 400;");
            connection.Execute("PRAGMA optimize = 0x10002;");
        }
        finally
        {
            connections.Return(connection);
        }

        return Task.CompletedTask;
    }
}
