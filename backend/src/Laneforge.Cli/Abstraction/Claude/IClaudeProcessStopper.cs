using System.Diagnostics;

namespace Laneforge.Cli.Abstraction.Claude;

internal interface IClaudeProcessStopper
{
    Task<bool> StopAsync(Process process);
}
