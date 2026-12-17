using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Identity;
using Laneforge.Common.Abstraction.Environment;

namespace Laneforge.Cli.Commands.Mcp;

[RegisterCommands]
internal sealed class McpCommand(IAgentFactory agents, McpServer server, IUserEnvironment environment, TerminalStreams streams)
{
    private const string ClaudeCode = "claude-code";
    private const string ClaudeSessionVariable = "CLAUDE_CODE_SESSION_ID";

    /// <summary>Run the Laneforge MCP server for an agent over stdio</summary>
    /// <param name="agentId">Agent id, for example claude-code or codex</param>
    /// <param name="cancellationToken">Stops the server</param>
    [Command("mcp")]
    public Task RunAsync([Argument] string agentId, CancellationToken cancellationToken = default)
    {
        var agent = agents.Get(new AgentId(agentId)).Descriptor.Id;
        var session = agent.Value == ClaudeCode && environment.Variable(ClaudeSessionVariable) is { Length: > 0 } id ? id : null;
        var context = new McpContext(agent, Environment.CurrentDirectory, session, ConsoleApp.Version);
        return server.RunAsync(context, streams.Input, streams.RawOutput, cancellationToken);
    }
}
