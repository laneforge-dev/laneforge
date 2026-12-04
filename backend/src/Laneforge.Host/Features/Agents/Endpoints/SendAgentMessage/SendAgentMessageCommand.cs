namespace Laneforge.Host.Features.Agents.Endpoints.SendAgentMessage;

internal sealed record SendAgentMessageCommand(Guid AgentId, string Prompt) : ICommand<AgentSessionContract>;
