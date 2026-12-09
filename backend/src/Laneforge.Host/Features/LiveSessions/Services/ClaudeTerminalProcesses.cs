using System.Diagnostics;
using System.Text.Json;
using Laneforge.Core.Agents.ClaudeCode;
using Laneforge.Core.Agents.Common;

namespace Laneforge.Host.Features.LiveSessions.Services;

[SingletonService(typeof(IClaudeTerminalProcesses))]
internal sealed class ClaudeTerminalProcesses(
    IAgentExecutableLocator executables,
    AgentCliRunner cli,
    IOptions<ClaudeCodeOptions> options) : IClaudeTerminalProcesses
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(4);

    public async Task<bool?> IsActiveAsync(string externalSessionId, CancellationToken cancellationToken)
    {
        if (executables.TryResolve("claude", options.Value.ExecutablePath) is not { } executable
            || await cli.RunAsync(executable, ["agents", "--json"], Timeout, cancellationToken) is not { } output)
        {
            return null;
        }

        try
        {
            using var list = JsonDocument.Parse(output);
            if (list.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return list.RootElement.EnumerateArray().Any(agent =>
                agent.ValueKind == JsonValueKind.Object
                && agent.TryGetProperty("sessionId", out var id)
                && id.ValueKind == JsonValueKind.String
                && string.Equals(id.GetString(), externalSessionId, StringComparison.OrdinalIgnoreCase));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static bool HasExited(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            return process.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
