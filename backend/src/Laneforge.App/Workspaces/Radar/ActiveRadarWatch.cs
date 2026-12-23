namespace Laneforge.App.Workspaces.Radar;

internal readonly record struct ActiveRadarWatch(WatchedLane Lane, IDisposable Watch);
