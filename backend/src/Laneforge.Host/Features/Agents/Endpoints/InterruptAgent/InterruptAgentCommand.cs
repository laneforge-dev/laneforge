namespace Laneforge.Host.Features.Agents.Endpoints.InterruptAgent;

internal sealed record InterruptAgentCommand(Guid AgentId) : ICommand<AgentSessionContract>;
