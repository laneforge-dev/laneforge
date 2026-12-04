using System.Diagnostics;
using System.Runtime.Versioning;

namespace Laneforge.Core.Agents.Common.ProcessLaunch;

[SingletonService(typeof(IAgentProcessLauncher))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsAgentProcessLauncher : IAgentProcessLauncher
{
    private readonly string _commandShell;
    private readonly Lazy<WindowsJobObject?> _job = new(WindowsJobObject.TryCreate);

    public WindowsAgentProcessLauncher()
        : this(Environment.GetEnvironmentVariable("ComSpec") is { Length: > 0 } comSpec ? comSpec : "cmd.exe")
    {
    }

    internal WindowsAgentProcessLauncher(string commandShell)
    {
        _commandShell = commandShell;
    }

    public ProcessStartInfo CreateStartInfo(string executablePath, string? workingDirectory, IReadOnlyList<string> arguments)
    {
        if (!WindowsCommandLine.RequiresCommandShell(executablePath))
        {
            return AgentProcessStartInfo.Create(executablePath, workingDirectory, arguments);
        }

        var startInfo = AgentProcessStartInfo.Create(_commandShell, workingDirectory, []);
        startInfo.Arguments = WindowsCommandLine.BuildCommandShellArguments(executablePath, arguments);
        return startInfo;
    }

    public Process? Start(ProcessStartInfo startInfo)
    {
        var process = Process.Start(startInfo);
        if (process is not null)
        {
            _job.Value?.TryAssign(process);
        }

        return process;
    }
}
