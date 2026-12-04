namespace Laneforge.Host.Features.Agents.Endpoints.ClearAgent;

internal sealed record ClearAgentCommand(Guid AgentId) : ICommand<AgentSessionContract>;
