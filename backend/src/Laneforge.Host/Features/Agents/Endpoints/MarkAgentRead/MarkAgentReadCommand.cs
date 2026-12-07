namespace Laneforge.Host.Features.Agents.Endpoints.MarkAgentRead;

internal sealed record MarkAgentReadCommand(Guid AgentId) : ICommand<AgentSessionContract>;
