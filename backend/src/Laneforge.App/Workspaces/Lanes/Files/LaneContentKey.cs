namespace Laneforge.App.Workspaces.Lanes.Files;

internal readonly record struct LaneContentKey(LaneContentKind Kind, string Commit, string Path);
