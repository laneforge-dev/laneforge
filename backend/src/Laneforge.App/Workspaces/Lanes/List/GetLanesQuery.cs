using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.List;

public sealed record GetLanesQuery(Guid RepositoryId) : IQuery<IReadOnlyList<LaneContract>>;
