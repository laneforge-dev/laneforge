using Laneforge.App.Workspaces.Lanes.Models;

namespace Laneforge.App.Workspaces.Radar;

internal readonly record struct RadarTarget(LaneRecord Lane, string Head, string BaseCommit, DisplayText? BaseError);
