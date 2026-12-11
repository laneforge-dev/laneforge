namespace Laneforge.Host.Features.LaneDeletions.Endpoints.CancelLaneDeletion;

internal sealed record CancelLaneDeletionCommand(Guid RepositoryId, string LaneId) : ICommand;
