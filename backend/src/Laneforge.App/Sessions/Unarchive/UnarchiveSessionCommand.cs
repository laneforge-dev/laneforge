using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.Unarchive;

public sealed record UnarchiveSessionCommand(Guid SessionId) : ICommand<AgentSessionContract>;
