using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.GetEvents;

public sealed record GetSessionEventsQuery(Guid SessionId, long? After, long? Before, int Limit) : IQuery<IReadOnlyList<AgentEventContract>>;
