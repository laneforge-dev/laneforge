using System.Collections.Concurrent;
using System.Text;
using Laneforge.Agents.Codex.AppServer;
using Laneforge.Agents.Codex.Installation;
using Laneforge.Agents.Codex.Parsing;
using Laneforge.Agents.Codex.Protocol.Daemon;
using Laneforge.Agents.Codex.Protocol.Requests;
using Laneforge.Agents.Common.Diagnostics;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Installation;
using Laneforge.Agents.Common.Processes;
using Laneforge.Common.Abstraction.Runtime;
using Laneforge.Common.Runtime;
using Microsoft.Extensions.Logging;

namespace Laneforge.Agents.Codex.Daemon;

[SingletonService]
internal sealed class CodexDaemon(
    CodexLocations locations,
    AgentExecutables executables,
    AgentCli cli,
    IRuntimeFactory runtime,
    IBufferPool pool,
    TimeProvider time,
    IOptions<CodexOptions> options,
    ILogger<CodexDaemon> logger)
{
    private readonly IRuntimeCache<string, CodexDaemonStatus> _status = runtime.CreateCache<string, CodexDaemonStatus>(
        new RuntimeCacheOptions("codex-daemon-status") { Lifetime = options.Value.DaemonStatusLifetime }, StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, bool> _reportedFallback = new(StringComparer.Ordinal);

    public async Task<CodexDaemonStatus> StatusAsync(AgentSettings settings, CancellationToken cancellationToken) =>
        await _status.GetOrCreateAsync(locations.Home(settings), settings, (_, state, token) => ReadAsync(state, token), cancellationToken);

    public void MarkUnavailable(AgentSettings settings) => _status.Invalidate(locations.Home(settings));

    public void ReportFallback(AgentSettings settings, CodexDaemonStatus status)
    {
        var home = locations.Home(settings);
        if (_reportedFallback.TryAdd(home, true))
        {
            AgentsLog.DaemonFallback(logger, home, Reason(status));
        }
    }

    public static CodexDaemonStatus Parse(string output)
    {
        if (!JsonLine.TryRead(Encoding.UTF8.GetBytes(output.Trim()), CodexJsonContext.Default.DaemonVersionJson, out var version))
        {
            return CodexDaemonStatus.NotRunning;
        }

        var running = string.Equals(version.Status, "running", StringComparison.OrdinalIgnoreCase);
        return new CodexDaemonStatus(
            running,
            AgentVersion.TryParse(version.CliVersion, out var cliVersion) ? cliVersion : null,
            AgentVersion.TryParse(version.AppServerVersion, out var serverVersion) ? serverVersion : null,
            false,
            running && version.SocketPath is { Length: > 0 } socket ? socket : null);
    }

    private async Task<CodexDaemonStatus> ReadAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        var lookup = await executables.FindAsync(locations.InstallQuery(settings), cancellationToken);
        if (!lookup.Found)
        {
            return CodexDaemonStatus.NotRunning;
        }

        var result = await cli.RunAsync(
            new AgentProcessStart(lookup.Path!, ["app-server", "daemon", "version"], null, locations.Environment(settings)),
            options.Value.RequestTimeout,
            cancellationToken);
        var status = result.Succeeded ? Parse(result.Output) : CodexDaemonStatus.NotRunning;
        if (!status.Running || status.SocketPath is null)
        {
            return status;
        }

        var signedIn = await IsSignedInAsync(status.SocketPath, cancellationToken);
        var hooksExecutable = signedIn && await HooksExecutableAsync(status.SocketPath, locations.Home(settings), cancellationToken);
        return status with { SignedIn = signedIn, HooksExecutable = hooksExecutable };
    }

    private async Task<bool> IsSignedInAsync(string socketPath, CancellationToken cancellationToken)
    {
        try
        {
            var codex = options.Value;
            var transport = await CodexDaemonTransport.ConnectAsync(socketPath, pool, codex.DaemonConnectTimeout, cancellationToken);
            await using var client = await CodexAppServerClient.OpenAsync(transport, pool, time, codex, cancellationToken);
            using var response = await client.RequestAsync(CodexMethods.AccountRead, new AccountReadParams(false), CodexJsonContext.Default.AccountReadParams, cancellationToken);
            var signedIn = CodexAccount.Read(response) == CodexLoginState.SignedIn;
            await client.CloseAsync(cancellationToken);
            return signedIn;
        }
        catch (Exception exception) when (exception is CodexDaemonUnavailableException or CodexRpcException or IOException)
        {
            return false;
        }
    }

    private async Task<bool> HooksExecutableAsync(string socketPath, string cwd, CancellationToken cancellationToken)
    {
        try
        {
            var codex = options.Value;
            var transport = await CodexDaemonTransport.ConnectAsync(socketPath, pool, codex.DaemonConnectTimeout, cancellationToken);
            await using var client = await CodexAppServerClient.OpenAsync(transport, pool, time, codex, cancellationToken);
            using var response = await client.RequestAsync(
                CodexMethods.HooksList, new HooksListParams([cwd]), CodexJsonContext.Default.HooksListParams, cancellationToken);
            var result = response.Read(CodexJsonContext.Default.HooksListResult);
            await client.CloseAsync(cancellationToken);
            if (result?.Data is not { } inventories)
            {
                return false;
            }

            foreach (var inventory in inventories)
            {
                if (HasAccessDenied(inventory.Warnings) || HasAccessDenied(inventory.Errors))
                {
                    return false;
                }
            }

            return true;
        }
        catch (Exception exception) when (exception is CodexDaemonUnavailableException or CodexRpcException or IOException)
        {
            return false;
        }
    }

    private static bool HasAccessDenied(IReadOnlyList<string>? messages)
    {
        if (messages is null)
        {
            return false;
        }

        foreach (var message in messages)
        {
            if (message.Contains("Access is denied", StringComparison.OrdinalIgnoreCase)
                || message.Contains("os error 5", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string Reason(CodexDaemonStatus status) => status switch
    {
        { Running: false } => "not running",
        { Outdated: true } => "outdated",
        { SignedIn: false } => "not signed in",
        { HooksExecutable: false } => "hooks not executable",
        _ => "not reachable"
    };
}
