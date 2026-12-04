namespace Laneforge.Host.Features.Agents.Endpoints.ChangeAgentMode;

internal sealed record ChangeAgentModeCommand(Guid AgentId, string Mode) : ICommand<AgentSessionContract>;
