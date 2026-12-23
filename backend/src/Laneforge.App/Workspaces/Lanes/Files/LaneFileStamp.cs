namespace Laneforge.App.Workspaces.Lanes.Files;

internal readonly record struct LaneFileStamp(DateTime LastWriteTimeUtc, long Length);
