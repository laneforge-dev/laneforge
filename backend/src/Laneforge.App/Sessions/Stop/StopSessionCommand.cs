using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Stop;

public sealed record StopSessionCommand(Guid SessionId) : ICommand<AgentSessionContract>;
