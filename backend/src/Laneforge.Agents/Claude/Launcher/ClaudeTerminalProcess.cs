namespace Laneforge.Agents.Claude.Launcher;

[SingletonService]
internal sealed class ClaudeTerminalProcess(IProcessRunner runner)
{
    public IRunningProcess Start(string executable, IReadOnlyList<string> arguments, string? workingDirectory, string sessionFile)
    {
        AgentsMetrics.ProcessStarted();
        return runner.Start(new ProcessRequest(executable, arguments)
        {
            WorkingDirectory = workingDirectory,
            Environment = new Dictionary<string, string?>(StringComparer.Ordinal) { [ClaudeSessionFile.Variable] = sessionFile },
            Launch = ProcessLaunch.InheritConsole
        });
    }
}
