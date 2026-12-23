using System.Globalization;
using System.Text;
using Laneforge.Agents.Claude.UsageLimits;
using Laneforge.Agents.Common.Processes;

namespace Laneforge.Agents.Claude.Installation;

[SingletonService]
internal sealed class ClaudeAuthReader(ClaudeProcessEnvironment environment, AgentCli cli, IOptions<ClaudeOptions> options)
{
    public async Task<ClaudeAuthStatus?> ReadAsync(string executable, CancellationToken cancellationToken)
    {
        var result = await cli.RunAsync(
            new AgentProcessStart(executable, ["auth", "status", "--json"], null, environment.Probe()),
            options.Value.ProbeTimeout,
            cancellationToken);
        return result.Started && !result.TimedOut ? Parse(result.Output) : null;
    }

    public static ClaudeAuthStatus? Parse(string output)
    {
        if (!JsonLine.TryRead(Encoding.UTF8.GetBytes(output), ClaudeToolsJsonContext.Default.ClaudeAuthStatusJson, out var status))
        {
            return null;
        }

        var method = status.AuthMethod switch
        {
            null or "" => AgentLoginMethod.Unknown,
            "api_key" or "apiKey" or "api-key" => AgentLoginMethod.ApiKey,
            _ when status.ApiKeySource is { Length: > 0 } source && source != "none" => AgentLoginMethod.ApiKey,
            _ => AgentLoginMethod.Subscription
        };
        DateTimeOffset? expires = DateTimeOffset.TryParse(status.LoginExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : null;
        return new ClaudeAuthStatus(status.LoggedIn == true, method, status.Email, expires, ClaudePlans.From(status));
    }
}
