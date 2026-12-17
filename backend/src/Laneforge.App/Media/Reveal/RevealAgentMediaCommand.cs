using Mediator;

namespace Laneforge.App.Media.Reveal;

public sealed record RevealAgentMediaCommand(Guid SessionId, Guid MediaId) : ICommand;
