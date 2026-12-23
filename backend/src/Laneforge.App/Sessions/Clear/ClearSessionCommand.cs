using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Clear;

public sealed record ClearSessionCommand(Guid SessionId) : ICommand<AgentSessionContract>;
