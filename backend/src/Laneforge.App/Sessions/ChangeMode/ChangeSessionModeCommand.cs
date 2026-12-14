using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.ChangeMode;

public sealed record ChangeSessionModeCommand(Guid SessionId, string Mode) : ICommand<AgentSessionContract>;
