namespace Laneforge.Contracts.Features.Radar.Endpoints.CreateLane;

public sealed record CreateLaneRequest(string Name, string? BaseBranch = null);
