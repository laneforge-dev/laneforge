namespace Laneforge.Contracts.Features.LaneDeletions.Endpoints.DeleteLane;

public sealed record DeleteLaneRequest(bool RemoveWorktree, bool RemoveAgentFiles, bool WhenFinished);
