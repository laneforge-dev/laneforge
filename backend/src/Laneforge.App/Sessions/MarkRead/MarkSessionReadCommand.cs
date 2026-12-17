using Laneforge.Contracts.Sessions.Models;
using Mediator;

namespace Laneforge.App.Sessions.MarkRead;

public sealed record MarkSessionReadCommand(Guid SessionId) : ICommand<AgentSessionContract>;
