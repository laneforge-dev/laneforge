using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Laneforge.Cli.Abstraction.Claude;
using Laneforge.Contracts.Features.LiveSessions.Models;
using Laneforge.Core.Abstraction.Agents;

namespace Laneforge.Cli.Features.Claude;

[SingletonService]
internal sealed class ClaudeLauncher(
    IAgentExecutableLocator executables,
    IAgentProcessLauncher launcher,
    IClaudeProcessStopper stopper,
    ClaudeAgents agents,
    HostClient host)
{
    private const string ExecutableVariable = "LANEFORGE_CLAUDE_PATH";
    private const string PluginVariable = "LANEFORGE_CLAUDE_PLUGIN_DIR";
    private const string DataVariable = "LANEFORGE_DATA_DIR";
    private const string SessionFileVariable = "LANEFORGE_CLAUDE_SESSION_FILE";
    private const int HandoffAttempts = 3;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly Guid _launchId = Guid.NewGuid();
    private readonly Lock _gate = new();
    private Process? _child;
    private volatile bool _terminating;
    private volatile bool _stopping;

    public async Task<int> RunAsync(IReadOnlyList<string> arguments)
    {
        if (executables.TryResolve("claude", Variable(ExecutableVariable)) is not { } executable)
        {
            await Console.Error.WriteLineAsync("Claude Code was not found. Install it and make sure claude is on your PATH.");
            return 1;
        }

        var plugin = ResolvePluginDirectory();
        if (!File.Exists(Path.Combine(plugin, ".claude-plugin", "plugin.json")))
        {
            await Console.Error.WriteLineAsync($"The Laneforge Claude plugin is missing at {plugin}. Run the Laneforge installer.");
            return 1;
        }

        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, OnInterrupt);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnTerminate);
        var directory = Directory.CreateTempSubdirectory("laneforge-claude-");
        try
        {
            var sessionFile = Path.Combine(directory.FullName, "session.json");
            var claudeArguments = arguments;
            string? workingDirectory = null;
            while (true)
            {
                var result = await RunTerminalAsync(executable, plugin, claudeArguments, workingDirectory, sessionFile);
                if (result.Resume is not { } session)
                {
                    return result.ExitCode;
                }

                claudeArguments = ["--resume", session.SessionId];
                workingDirectory = session.Cwd;
            }
        }
        finally
        {
            try
            {
                directory.Delete(true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private async Task<TerminalResult> RunTerminalAsync(
        string executable,
        string plugin,
        IReadOnlyList<string> arguments,
        string? workingDirectory,
        string sessionFile)
    {
        File.Delete(sessionFile);
        var startInfo = launcher.CreateStartInfo(executable, workingDirectory, ["--plugin-dir", plugin, .. arguments]);
        startInfo.RedirectStandardInput = false;
        startInfo.RedirectStandardOutput = false;
        startInfo.RedirectStandardError = false;
        startInfo.StandardInputEncoding = null;
        startInfo.StandardOutputEncoding = null;
        startInfo.StandardErrorEncoding = null;
        startInfo.CreateNoWindow = false;
        startInfo.Environment[SessionFileVariable] = sessionFile;

        Process? child;
        try
        {
            child = launcher.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            await Console.Error.WriteLineAsync($"Claude Code could not be started: {exception.Message}");
            return new TerminalResult(1, null);
        }

        if (child is null)
        {
            return new TerminalResult(1, null);
        }

        using (child)
        {
            lock (_gate)
            {
                _child = child;
            }

            using var polling = new CancellationTokenSource();
            var monitoring = MonitorAsync(child, executable, sessionFile, polling.Token);
            await child.WaitForExitAsync(CancellationToken.None);
            lock (_gate)
            {
                _child = null;
            }

            await polling.CancelAsync();
            var handoff = await monitoring;
            return handoff is null || _terminating
                ? new TerminalResult(child.ExitCode, null)
                : await HandOffAsync(executable, handoff, child.Id);
        }
    }

    private async Task<ClaudeSession?> MonitorAsync(
        Process child,
        string executable,
        string sessionFile,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && !_terminating)
            {
                if (await ClaudeSession.ReadAsync(sessionFile, cancellationToken) is { } session
                    && await host.PostLauncherAsync(Contract("running", session, child.Id), cancellationToken) == "stop"
                    && await agents.ListAsync(executable, cancellationToken) is { } active
                    && active.Any(agent => agent.IsIdleSession(session, child.Id))
                    && !cancellationToken.IsCancellationRequested && !_terminating)
                {
                    _stopping = true;
                    return await stopper.StopAsync(child) ? session : null;
                }

                await Task.Delay(PollInterval, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }

        return null;
    }

    private async Task<TerminalResult> HandOffAsync(string executable, ClaudeSession session, int pid)
    {
        string? transfer = null;
        for (var attempt = 0; attempt < HandoffAttempts && transfer != "moved"; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(PollInterval);
            }

            transfer = await host.PostLauncherAsync(Contract("exited", session, pid), CancellationToken.None);
        }

        if (transfer != "moved")
        {
            await Console.Error.WriteLineAsync($"Laneforge could not confirm the handoff for Claude session {session.SessionId}.");
            return new TerminalResult(1, null);
        }

        _stopping = false;
        await Console.Out.WriteLineAsync("Claude session moved to Laneforge. Press Enter to bring it back here.");
        if (await Console.In.ReadLineAsync() is null)
        {
            return new TerminalResult(0, null);
        }

        var status = await host.PostLauncherAsync(Contract("return", session, pid), CancellationToken.None);
        if (status == "busy")
        {
            await Console.Out.WriteLineAsync("Waiting for Claude to finish its turn in Laneforge...");
            while (status == "busy")
            {
                await Task.Delay(PollInterval);
                status = await host.PostLauncherAsync(Contract("return", session, pid), CancellationToken.None);
            }
        }

        var active = status == "returned" ? await agents.ListAsync(executable, CancellationToken.None) : null;
        if (active is null || active.Any(agent => agent.Matches(session)))
        {
            await Console.Error.WriteLineAsync($"Laneforge could not verify that Claude session {session.SessionId} was released.");
            return new TerminalResult(1, null);
        }

        return new TerminalResult(0, session);
    }

    private ClaudeLauncherContract Contract(string phase, ClaudeSession session, int pid) =>
        new(phase, session.SessionId, _launchId, pid);

    private void OnInterrupt(PosixSignalContext context)
    {
        lock (_gate)
        {
            context.Cancel = _child is not null || _stopping;
        }
    }

    private void OnTerminate(PosixSignalContext context)
    {
        lock (_gate)
        {
            _terminating = true;
            if (_child is { } child)
            {
                context.Cancel = true;
                _ = stopper.StopAsync(child);
            }
        }
    }

    private static string ResolvePluginDirectory() =>
        Variable(PluginVariable) ?? Path.Combine(
            Variable(DataVariable) ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".laneforge"),
            "plugins",
            "claude-code",
            "laneforge");

    private static string? Variable(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;

    private sealed record TerminalResult(int ExitCode, ClaudeSession? Resume);
}
