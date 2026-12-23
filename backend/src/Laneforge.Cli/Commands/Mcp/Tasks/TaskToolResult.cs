namespace Laneforge.Cli.Commands.Mcp.Tasks;

internal sealed record TaskToolResult(string Text, bool IsError, byte[]? Structured);
