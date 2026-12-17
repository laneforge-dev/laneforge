using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Laneforge.Common.Processes.Windows;

[SupportedOSPlatform("windows")]
internal static partial class WindowsConsole
{
    private const uint CtrlCEvent = 0;

    public static bool SendInterrupt(int processId)
    {
        FreeConsole();
        return AttachConsole((uint)processId)
               && SetConsoleCtrlHandler(0, true)
               && GenerateConsoleCtrlEvent(CtrlCEvent, 0);
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint processId);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GenerateConsoleCtrlEvent(uint controlEvent, uint processGroupId);
}
