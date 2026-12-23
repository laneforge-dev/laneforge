using Laneforge.App.Workspaces.Radar;

namespace Laneforge.App.Abstraction.Workspaces;

internal interface IRadarLaneWatchFactory
{
    IDisposable Start(WatchedLane lane, Action<WatchedLane, string> changed, Action<WatchedLane> overflowed, Action<WatchedLane> gitChanged);
}
