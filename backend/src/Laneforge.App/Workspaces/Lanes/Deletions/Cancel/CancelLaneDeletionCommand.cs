using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Cancel;

public sealed record CancelLaneDeletionCommand(Guid RepositoryId, Guid LaneId) : ICommand;
