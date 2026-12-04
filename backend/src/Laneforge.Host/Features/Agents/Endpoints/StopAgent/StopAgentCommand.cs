namespace Laneforge.Host.Features.Agents.Endpoints.StopAgent;

internal sealed record StopAgentCommand(Guid AgentId) : ICommand<AgentSessionContract>;
