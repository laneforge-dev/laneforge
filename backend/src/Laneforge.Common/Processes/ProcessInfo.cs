using Laneforge.Common.Abstraction.Processes;

namespace Laneforge.Common.Processes;

[SingletonService(typeof(IProcessInfo))]
internal sealed class ProcessInfo : IProcessInfo
{
    public bool HasExited(int processId)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            return process.HasExited;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return true;
        }
    }
}
