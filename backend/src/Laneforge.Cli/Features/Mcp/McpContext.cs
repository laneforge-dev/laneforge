using Laneforge.Cli.Common.Processes;
using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Cli.Features.Mcp;

internal sealed record McpContext(
    AgentVendorContract Vendor,
    string? Cwd,
    string? EnvironmentSessionId,
    int? ParentProcessId,
    string? Version)
{
    private const string ClaudeSessionVariable = "CLAUDE_CODE_SESSION_ID";

    public static McpContext FromProcess(AgentVendorContract vendor, string? version) =>
        new(
            vendor,
            Environment.CurrentDirectory,
            vendor == AgentVendorContract.ClaudeCode && Environment.GetEnvironmentVariable(ClaudeSessionVariable) is { Length: > 0 } session
                ? session
                : null,
            ParentProcess.TryGetId(),
            version);
}
