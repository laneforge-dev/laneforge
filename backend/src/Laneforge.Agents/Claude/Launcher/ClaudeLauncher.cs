using Laneforge.Agents.Claude.LiveSessions;
using Laneforge.Agents.Common.Executables;
using Laneforge.Agents.Common.Plugins;
using Laneforge.Agents.Common.Transcripts;

namespace Laneforge.Agents.Claude.Launcher;

[SingletonService]
internal sealed class ClaudeLauncher(
    ClaudeLocations locations,
    AgentExecutables executables,
    ClaudeTerminalProcess terminal,
    IProcessControl processControl,
    ClaudeAgentsProbe probe,
    PluginFiles plugins) : IAgentLauncher
{
    private const int HandoffAttempts = 3;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    public async Task<int> LaunchAsync(AgentLaunchRequest request, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        var executable = await executables.ResolveAsync(ClaudeAgent.Definition, locations.InstallQuery(request.Settings), cancellationToken);
        var plugin = plugins.Installed(ClaudeAgent.Id);
        if (!plugins.IsComplete(plugin))
        {
            await Console.Error.WriteLineAsync($"The Laneforge Claude plugin is missing at {plugin}. Run `laneforge-cli hooks install claude-code`.");
            return 1;
        }

        var run = new ClaudeLaunch(Guid.NewGuid(), executable, plugin, request.Settings);
        ClaudeConsoleModes.EnableInterrupts();
        using var signals = run.RegisterSignals(processControl);
        var directory = Directory.CreateTempSubdirectory("laneforge-claude-");
        try
        {
            var arguments = request.Arguments;
            string? workingDirectory = request.WorkingDirectory;
            var sessionFile = Path.Combine(directory.FullName, "session.json");
            while (true)
            {
                var result = await RunTerminalAsync(run, arguments, workingDirectory, sessionFile, host, cancellationToken);
                if (result.Resume is not { } session)
                {
                    return result.ExitCode;
                }

                arguments = ["--resume", session.SessionId];
                workingDirectory = session.Cwd;
            }
        }
        finally
        {
            TranscriptPaths.TryDeleteDirectory(directory.FullName);
        }
    }

    private async Task<ClaudeTerminalResult> RunTerminalAsync(
        ClaudeLaunch run, IReadOnlyList<string> arguments, string? workingDirectory, string sessionFile, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        File.Delete(sessionFile);
        var modes = ClaudeConsoleModes.Capture();
        IRunningProcess child;
        try
        {
            child = terminal.Start(run.Executable, ["--plugin-dir", run.Plugin, .. arguments], workingDirectory, sessionFile);
        }
        catch (ProcessStartException exception)
        {
            await Console.Error.WriteLineAsync($"{ClaudeAgent.DisplayName} could not be started: {exception.Message}");
            return new ClaudeTerminalResult(1, null);
        }

        await using (child)
        {
            run.Child = child;
            using var polling = new CancellationTokenSource();
            var monitoring = MonitorAsync(run, child.Id, sessionFile, host, polling.Token);
            var exitCode = await child.WaitForExitAsync(CancellationToken.None);
            run.Child = null;
            modes.Restore();
            await polling.CancelAsync();
            var handoff = await monitoring;
            return handoff is null || run.Terminating
                ? new ClaudeTerminalResult(exitCode, null)
                : await HandOffAsync(run, handoff, child.Id, host, cancellationToken);
        }
    }

    private async Task<ClaudeSessionFile?> MonitorAsync(ClaudeLaunch run, int pid, string sessionFile, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && !run.Terminating)
            {
                if (await ClaudeSessionFile.ReadAsync(sessionFile, cancellationToken) is { } session
                    && await host.ReportAsync(Report(run, session, pid, AgentLaunchPhase.Running), cancellationToken) == AgentLaunchDecision.Stop
                    && await IsIdleAsync(run, session, pid, cancellationToken)
                    && !cancellationToken.IsCancellationRequested && !run.Terminating)
                {
                    run.Stopping = true;
                    return await ClaudeLaunch.StopAsync(processControl, pid) ? session : null;
                }

                await Task.Delay(PollInterval, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }

        return null;
    }

    private async Task<bool> IsIdleAsync(ClaudeLaunch run, ClaudeSessionFile session, int pid, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var agent in await probe.ListAsync(run.Executable, cancellationToken))
            {
                if (agent.IsIdle(session.SessionId, pid))
                {
                    return true;
                }
            }
        }
        catch (AgentProtocolException)
        {
        }

        return false;
    }

    private async Task<ClaudeTerminalResult> HandOffAsync(ClaudeLaunch run, ClaudeSessionFile session, int pid, IAgentLaunchHost host, CancellationToken cancellationToken)
    {
        var decision = AgentLaunchDecision.Run;
        for (var attempt = 0; attempt < HandoffAttempts && decision != AgentLaunchDecision.Moved; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(PollInterval, cancellationToken);
            }

            decision = await host.ReportAsync(Report(run, session, pid, AgentLaunchPhase.Exited), cancellationToken);
        }

        if (decision != AgentLaunchDecision.Moved)
        {
            await Console.Error.WriteLineAsync($"Laneforge could not confirm the handoff for Claude session {session.SessionId}.");
            return new ClaudeTerminalResult(1, null);
        }

        run.Stopping = false;
        await Console.Out.WriteLineAsync("Claude session moved to Laneforge. Press Enter to bring it back here.");
        if (await Console.In.ReadLineAsync(cancellationToken) is null)
        {
            return new ClaudeTerminalResult(0, null);
        }

        decision = await host.ReportAsync(Report(run, session, pid, AgentLaunchPhase.Return), cancellationToken);
        if (decision == AgentLaunchDecision.Busy)
        {
            await Console.Out.WriteLineAsync("Waiting for Claude to finish its turn in Laneforge...");
            while (decision == AgentLaunchDecision.Busy)
            {
                await Task.Delay(PollInterval, cancellationToken);
                decision = await host.ReportAsync(Report(run, session, pid, AgentLaunchPhase.Return), cancellationToken);
            }
        }

        if (decision != AgentLaunchDecision.Returned || await IsStillHeldAsync(run, session, cancellationToken))
        {
            await Console.Error.WriteLineAsync($"Laneforge could not verify that Claude session {session.SessionId} was released.");
            return new ClaudeTerminalResult(1, null);
        }

        return new ClaudeTerminalResult(0, session);
    }

    private async Task<bool> IsStillHeldAsync(ClaudeLaunch run, ClaudeSessionFile session, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var agent in await probe.ListAsync(run.Executable, cancellationToken))
            {
                if (agent.Matches(session.SessionId))
                {
                    return true;
                }
            }

            return false;
        }
        catch (AgentProtocolException)
        {
            return true;
        }
    }

    private static AgentLaunchReport Report(ClaudeLaunch run, ClaudeSessionFile session, int pid, AgentLaunchPhase phase) =>
        new(ClaudeAgent.Id, session.SessionId, run.LaunchId, pid, phase);
}
