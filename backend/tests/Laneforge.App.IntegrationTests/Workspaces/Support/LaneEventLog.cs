using System.Collections.Concurrent;
using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.IntegrationTests.Workspaces.Support;

internal sealed class LaneEventLog
{
    public ConcurrentQueue<IEvent> Raised { get; } = new();
}
