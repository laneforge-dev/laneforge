namespace Laneforge.Host.Features.Agents.Endpoints.UnarchiveAgent;

internal sealed record UnarchiveAgentCommand(Guid AgentId) : ICommand<AgentSessionContract>;
