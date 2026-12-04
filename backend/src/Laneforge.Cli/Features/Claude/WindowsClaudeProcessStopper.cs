using System.Diagnostics;
using System.Runtime.Versioning;
using Laneforge.Cli.Abstraction.Claude;

namespace Laneforge.Cli.Features.Claude;

[SingletonService(typeof(IClaudeProcessStopper))]
[SupportedOSPlatform("windows")]
internal sealed class WindowsClaudeProcessStopper : IClaudeProcessStopper
{
    public bool Stop(Process process)
    {
        try
        {
            process.Kill(true);
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
