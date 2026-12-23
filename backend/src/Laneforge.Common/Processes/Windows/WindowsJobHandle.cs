using Microsoft.Win32.SafeHandles;

namespace Laneforge.Common.Processes.Windows;

internal sealed class WindowsJobHandle() : SafeHandleZeroOrMinusOneIsInvalid(true)
{
    protected override bool ReleaseHandle() => WindowsJobObject.Close(handle);
}
