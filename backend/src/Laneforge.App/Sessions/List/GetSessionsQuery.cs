using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.List;

public sealed record GetSessionsQuery(Guid? LaneId) : IQuery<IReadOnlyList<AgentSessionContract>>;
