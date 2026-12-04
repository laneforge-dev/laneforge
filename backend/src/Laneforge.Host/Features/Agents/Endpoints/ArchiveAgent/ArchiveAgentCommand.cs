namespace Laneforge.Host.Features.Agents.Endpoints.ArchiveAgent;

internal sealed record ArchiveAgentCommand(Guid AgentId) : ICommand<AgentSessionContract>;
