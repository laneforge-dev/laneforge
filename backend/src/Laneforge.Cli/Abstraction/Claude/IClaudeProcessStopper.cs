using System.Diagnostics;

namespace Laneforge.Cli.Abstraction.Claude;

internal interface IClaudeProcessStopper
{
    bool Stop(Process process);
}
