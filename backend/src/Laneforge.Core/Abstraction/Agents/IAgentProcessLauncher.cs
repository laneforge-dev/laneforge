using System.Diagnostics;

namespace Laneforge.Core.Abstraction.Agents;

internal interface IAgentProcessLauncher
{
    ProcessStartInfo CreateStartInfo(string executablePath, string? workingDirectory, IReadOnlyList<string> arguments);

    Process? Start(ProcessStartInfo startInfo);
}
