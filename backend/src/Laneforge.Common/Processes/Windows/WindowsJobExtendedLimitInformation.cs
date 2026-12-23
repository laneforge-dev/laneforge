using System.Runtime.InteropServices;

namespace Laneforge.Common.Processes.Windows;

[StructLayout(LayoutKind.Sequential)]
internal struct WindowsJobExtendedLimitInformation
{
    public WindowsJobBasicLimitInformation BasicLimitInformation;
    public WindowsJobIoCounters IoInfo;
    public nuint ProcessMemoryLimit;
    public nuint JobMemoryLimit;
    public nuint PeakProcessMemoryUsed;
    public nuint PeakJobMemoryUsed;
}
