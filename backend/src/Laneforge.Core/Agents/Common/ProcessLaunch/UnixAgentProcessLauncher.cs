using System.Diagnostics;
using System.Runtime.Versioning;

namespace Laneforge.Core.Agents.Common.ProcessLaunch;

[SingletonService(typeof(IAgentProcessLauncher))]
[UnsupportedOSPlatform("windows")]
internal sealed class UnixAgentProcessLauncher : IAgentProcessLauncher
{
    public ProcessStartInfo CreateStartInfo(string executablePath, string? workingDirectory, IReadOnlyList<string> arguments) =>
        AgentProcessStartInfo.Create(executablePath, workingDirectory, arguments);

    public Process? Start(ProcessStartInfo startInfo) => Process.Start(startInfo);
}
