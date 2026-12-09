namespace Laneforge.Host.Features.Media.Endpoints.RevealAgentMedia;

internal sealed record RevealAgentMediaCommand(Guid AgentId, Guid MediaId) : ICommand;
