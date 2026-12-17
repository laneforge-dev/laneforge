using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Interrupt;

public sealed record InterruptSessionCommand(Guid SessionId) : ICommand<AgentSessionContract>;
