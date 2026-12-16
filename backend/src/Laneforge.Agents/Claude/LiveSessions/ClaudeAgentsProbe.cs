using System.Text;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Claude.LiveSessions;

[SingletonService]
internal sealed class ClaudeAgentsProbe(ClaudeLocations locations, ClaudeProcessEnvironment environment, AgentExecutables executables, AgentCli cli, IOptions<ClaudeOptions> options)
{
    public async Task<IReadOnlyList<ClaudeRunningAgent>> ListAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(ClaudeAgent.Definition, locations.InstallQuery(settings), cancellationToken);
        return await ListAsync(executable, cancellationToken);
    }

    public async Task<IReadOnlyList<ClaudeRunningAgent>> ListAsync(string executable, CancellationToken cancellationToken)
    {
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, ["agents", "--json"], null, environment.Probe()),
            options.Value.ProbeTimeout,
            cancellationToken);
        if (!result.Succeeded)
        {
            throw new AgentProtocolException(ClaudeAgent.Id, "Claude Code did not list its running sessions.", new AgentFailure(AgentFailureReason.CommandFailed, result.Error));
        }

        return Parse(result.Output) ?? throw new AgentProtocolException(ClaudeAgent.Id, "Claude Code listed its running sessions in an unknown format.", new AgentFailure(AgentFailureReason.UnknownAnswer));
    }

    public static IReadOnlyList<ClaudeRunningAgent>? Parse(string output)
    {
        var bytes = Encoding.UTF8.GetBytes(output.Trim());
        if (bytes.Length == 0 || bytes[0] != (byte)'[')
        {
            return null;
        }

        try
        {
            var entries = System.Text.Json.JsonSerializer.Deserialize(bytes, ClaudeToolsJsonContext.Default.ClaudeAgentEntryArray);
            if (entries is null)
            {
                return null;
            }

            var running = new List<ClaudeRunningAgent>(entries.Length);
            foreach (var entry in entries)
            {
                if (entry is not null)
                {
                    running.Add(new ClaudeRunningAgent(entry.SessionId ?? string.Empty, entry.Pid ?? 0, entry.Status ?? string.Empty, entry.Kind ?? string.Empty));
                }
            }

            return running;
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
