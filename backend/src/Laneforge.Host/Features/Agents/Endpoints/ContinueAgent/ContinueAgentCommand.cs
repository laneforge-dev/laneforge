namespace Laneforge.Host.Features.Agents.Endpoints.ContinueAgent;

internal sealed record ContinueAgentCommand(Guid AgentId, bool TerminalClosed) : ICommand<AgentSessionContract>;
