using Laneforge.Common.Processes.Windows;

namespace Laneforge.Common.Processes;

public static class ProcessInterruptHelper
{
    public const string Command = "__interrupt";

    public static int Run(int processId) => OperatingSystem.IsWindows() && WindowsConsole.SendInterrupt(processId) ? 0 : 1;
}
