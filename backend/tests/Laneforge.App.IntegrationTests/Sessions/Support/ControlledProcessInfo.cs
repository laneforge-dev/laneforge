using Laneforge.Common.Abstraction.Processes;
using Laneforge.App.IntegrationTests.Support;

namespace Laneforge.App.IntegrationTests.Sessions.Support;

internal sealed class ControlledProcessInfo : IProcessInfo
{
    public bool Exited { get; set; }

    public bool HasExited(int processId) => Exited;
}
