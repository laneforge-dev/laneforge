using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence.Connections;
using Laneforge.App.Startup;

namespace Laneforge.App.IntegrationTests.Startup;

internal sealed class WorkspacesRecovery(StartupLog log, ILaneforgeStore store, LaneforgeConnectionPool pool, AppStartupGate gate)
    : RecordingRecovery(log, store, pool, gate)
{
    public override StartupRecoveryStage Stage => StartupRecoveryStage.Workspaces;
}
