namespace Laneforge.Host.Features.Radar.Endpoints.CreateLane;

internal sealed record CreateLaneCommand(Guid RepositoryId, string Name, string? BaseBranch) : ICommand<LaneContract>;
