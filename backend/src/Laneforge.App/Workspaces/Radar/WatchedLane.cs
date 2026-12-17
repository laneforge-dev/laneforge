namespace Laneforge.App.Workspaces.Radar;

internal readonly record struct WatchedLane(Guid RepositoryId, Guid LaneId, string Path);
