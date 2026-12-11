namespace Laneforge.Contracts.Features.Agents.Models;

public sealed record AgentMessageUpdatedContract(Guid AgentId, QueuedAgentMessageContract Message);
