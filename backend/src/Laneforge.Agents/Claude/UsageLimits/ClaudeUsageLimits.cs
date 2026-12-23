using System.Runtime.CompilerServices;
using Laneforge.Agents.Claude.Installation;
using Laneforge.Agents.Common.Diagnostics;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Processes;
using Laneforge.Agents.Common.UsageLimits;
using Laneforge.Common.Abstraction.Testing;
using Microsoft.Extensions.Logging;

namespace Laneforge.Agents.Claude.UsageLimits;

[SingletonService]
internal sealed class ClaudeUsageLimits(
    ClaudeLocations locations,
    ClaudeProcessEnvironment environment,
    AgentExecutables executables,
    AgentCli cli,
    ClaudeAuthReader auth,
    TimeProvider time,
    IOptions<ClaudeOptions> options,
    ILogger<ClaudeUsageLimits> logger) : IAgentUsageLimits, IResettableState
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
        UsageLimitTexts.Stopped(ClaudeAgent.DisplayName));

    public static readonly TimeSpan PlanLifetime = TimeSpan.FromMinutes(10);

    private volatile bool _disabled;
    private volatile ClaudePlanReading? _plan;

    public bool IsDisabled => _disabled;

    public ValueTask ResetAsync(CancellationToken cancellationToken)
    {
        _disabled = false;
        _plan = null;
        return ValueTask.CompletedTask;
    }

    public async Task<UsageLimitReading> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        if (_disabled)
        {
            return Disabled;
        }

        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        if (!lookup.Found)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, UsageLimitTexts.StartFailed(ClaudeAgent.DisplayName));
        }

        var executable = lookup.Path!;
        var planRead = PlanAsync(executable, cancellationToken);
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, Arguments, WorkingDirectory(), environment.Probe()),
            options.Value.UsageTimeout,
            cancellationToken);
        var plan = await planRead;
        if (!result.Started)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, UsageLimitTexts.StartFailed(ClaudeAgent.DisplayName));
        }

        if (result.TimedOut)
        {
            return UsageLimitReading.Failed(UsageLimitState.Unavailable, UsageLimitTexts.TimedOut(ClaudeAgent.DisplayName));
        }

        var parsed = ClaudeUsageParser.Parse(result.Output);
        if (parsed.ConsumedModelUsage)
        {
            _disabled = true;
            AgentsLog.ClaudeUsageDisabled(logger);
        }

        return parsed.Reading.State == UsageLimitState.Available ? parsed.Reading with { Plan = plan } : parsed.Reading;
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

    private async Task<string?> PlanAsync(string executable, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (_plan is { } cached && cached.Executable == executable && now - cached.ReadAt < PlanLifetime)
        {
            return cached.Plan;
        }

        if (await auth.ReadAsync(executable, cancellationToken) is not { } status)
        {
            return null;
        }

        _plan = new ClaudePlanReading(executable, status.Plan, now);
        return status.Plan;
    }

    private static string WorkingDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), "laneforge-usage");
        Directory.CreateDirectory(directory);
        return directory;
    }
}
