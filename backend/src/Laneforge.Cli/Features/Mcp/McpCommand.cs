using Laneforge.Contracts.Features.Agents.Models;

namespace Laneforge.Cli.Features.Mcp;

[RegisterCommands]
internal sealed class McpCommand(McpServer server)
{
    /// <summary>Run the Laneforge MCP server for Claude Code over stdio</summary>
    /// <param name="cancellationToken">Stops the server</param>
    [Command("mcp claude")]
    public Task ClaudeAsync(CancellationToken cancellationToken = default) =>
        RunAsync(AgentVendorContract.ClaudeCode, cancellationToken);

    /// <summary>Run the Laneforge MCP server for Codex over stdio</summary>
    /// <param name="cancellationToken">Stops the server</param>
    [Command("mcp codex")]
    public Task CodexAsync(CancellationToken cancellationToken = default) =>
        RunAsync(AgentVendorContract.Codex, cancellationToken);

    private async Task RunAsync(AgentVendorContract vendor, CancellationToken cancellationToken)
    {
        await using var input = Console.OpenStandardInput();
        await using var output = Console.OpenStandardOutput();
        await server.RunAsync(McpContext.FromProcess(vendor, ConsoleApp.Version), input, output, cancellationToken);
    }
}
