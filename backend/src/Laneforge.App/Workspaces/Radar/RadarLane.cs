using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Radar;

internal sealed record RadarLane(
    LaneRecord Lane,
    RadarLaneChanges Changes,
    bool DeletionPending,
    DisplayText? Error = null,
    string? BaseCommit = null,
    IReadOnlyList<string>? BaseConflicts = null);
