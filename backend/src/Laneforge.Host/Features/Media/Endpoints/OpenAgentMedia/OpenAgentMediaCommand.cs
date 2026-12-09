namespace Laneforge.Host.Features.Media.Endpoints.OpenAgentMedia;

internal sealed record OpenAgentMediaCommand(Guid AgentId, Guid MediaId) : ICommand;
