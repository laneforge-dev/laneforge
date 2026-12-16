using System.Runtime.CompilerServices;
using Laneforge.Agents.Common.Diagnostics;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Processes;
using Microsoft.Extensions.Logging;

namespace Laneforge.Agents.Claude.UsageLimits;

[SingletonService]
internal sealed class ClaudeUsageLimits(
    ClaudeLocations locations,
    ClaudeProcessEnvironment environment,
    AgentExecutables executables,
    AgentCli cli,
    IOptions<ClaudeOptions> options,
    ILogger<ClaudeUsageLimits> logger) : IAgentUsageLimits
{
    public static readonly IReadOnlyList<string> Arguments =
    [
        "-p", "/usage",
        "--output-format", "stream-json",
        "--verbose",
        "--no-session-persistence",
        "--strict-mcp-config",
        "--setting-sources", "project,local"
    ];

    private static readonly UsageLimitReading Disabled = UsageLimitReading.Failed(
        UsageLimitState.Unavailable,
        "Claude Code reported model usage while reading limits. Laneforge stopped reading Claude limits until it restarts.");

    private volatile bool _disabled;

    public bool IsDisabled => _disabled;

    public async Task<UsageLimitReading> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        if (_disabled)
        {
            return Disabled;
        }

        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        if (!lookup.Found)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code could not be started.");
        }

        var result = await cli.RunAsync(
            new AgentProcessStart(lookup.Path!, Arguments, WorkingDirectory(), environment.Probe()),
            options.Value.UsageTimeout,
            cancellationToken);
        if (!result.Started)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code could not be started.");
        }

        if (result.TimedOut)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, "Claude Code did not answer the usage request in time.");
        }

        var parsed = ClaudeUsageParser.Parse(result.Output);
        if (parsed.ConsumedModelUsage)
        {
            _disabled = true;
            AgentsLog.ClaudeUsageDisabled(logger);
        }

        return parsed.Reading;
    }

    public async IAsyncEnumerable<UsageLimitReading> Updates(AgentSettings settings, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }

        yield break;
    }

    private static string WorkingDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-usage");
        Directory.CreateDirectory(directory);
        return directory;
    }
}
