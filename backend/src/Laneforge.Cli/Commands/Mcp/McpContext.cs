using Laneforge.Agents.Models.Identity;

namespace Laneforge.Cli.Commands.Mcp;

internal sealed record McpContext(AgentId Agent, string? Cwd, string? SessionId, string? Version);
