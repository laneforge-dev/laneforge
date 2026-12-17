using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record OpenLaneInEditorRequest(string? Path = null);
