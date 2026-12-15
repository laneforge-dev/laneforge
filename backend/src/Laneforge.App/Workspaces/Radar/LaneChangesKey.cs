namespace Laneforge.App.Workspaces.Radar;

internal readonly record struct LaneChangesKey(Guid LaneId, string HeadCommit, string MergeBase, long DirtyStamp);
