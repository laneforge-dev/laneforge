namespace Laneforge.Host.Features.Radar.Endpoints.RemoveLane;

internal sealed record RemoveLaneCommand(Guid RepositoryId, string LaneId, bool DeleteFromDisk) : ICommand;
