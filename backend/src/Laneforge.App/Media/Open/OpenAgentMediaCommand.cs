using Mediator;

namespace Laneforge.App.Media.Open;

public sealed record OpenAgentMediaCommand(Guid SessionId, Guid MediaId) : ICommand;
