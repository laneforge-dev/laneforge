using Laneforge.App.Abstraction.Workspaces;

namespace Laneforge.App.Workspaces.Radar;

[SingletonService(typeof(IRadarLaneWatchFactory))]
internal sealed class RadarLaneWatchFactory(IOptions<RadarOptions> options) : IRadarLaneWatchFactory
{
    public IDisposable Start(WatchedLane lane, Action<WatchedLane, string> changed, Action<WatchedLane> overflowed, Action<WatchedLane> gitChanged) =>
        new RadarLaneWatch(lane, options.Value.WatcherBufferSize, changed, overflowed, gitChanged);
}
