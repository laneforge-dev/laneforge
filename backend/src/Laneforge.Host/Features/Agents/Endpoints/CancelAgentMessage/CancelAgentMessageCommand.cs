namespace Laneforge.Host.Features.Agents.Endpoints.CancelAgentMessage;

internal sealed record CancelAgentMessageCommand(Guid AgentId, Guid MessageId) : ICommand<AgentSessionContract>;
