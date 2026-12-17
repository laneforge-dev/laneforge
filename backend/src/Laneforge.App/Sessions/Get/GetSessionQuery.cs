using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Get;

public sealed record GetSessionQuery(Guid SessionId) : IQuery<AgentSessionContract>;
