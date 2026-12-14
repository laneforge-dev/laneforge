using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Continue;

public sealed record ContinueSessionCommand(Guid SessionId, bool TerminalClosed) : ICommand<AgentSessionContract>;
