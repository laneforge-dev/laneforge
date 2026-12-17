using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record RequestLaneDeletionRequest(LaneDeletionMode Mode, bool RemoveWorktree, bool RemoveAgentFiles);
