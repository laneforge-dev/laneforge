using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Laneforge.Common.Processes.Windows;

internal sealed partial class WindowsJobObject
{
    private const int ExtendedLimitInformationClass = 9;
    private const uint KillOnJobClose = 0x2000;
    private readonly WindowsJobHandle _handle;

    private WindowsJobObject(WindowsJobHandle handle) => _handle = handle;

    public static WindowsJobObject? TryCreate()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var handle = CreateJobObject(0, 0);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            return null;
        }

        var information = new WindowsJobExtendedLimitInformation
        {
            BasicLimitInformation = { LimitFlags = KillOnJobClose }
        };
        if (!SetInformationJobObject(handle, ExtendedLimitInformationClass, ref information, (uint)Unsafe.SizeOf<WindowsJobExtendedLimitInformation>()))
        {
            handle.Dispose();
            return null;
        }

        return new WindowsJobObject(handle);
    }

    public bool TryAssign(Process process)
    {
        try
        {
            return AssignProcessToJobObject(_handle, process.SafeHandle);
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    internal static bool Close(nint handle) => CloseHandle(handle);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateJobObjectW", SetLastError = true)]
    private static partial WindowsJobHandle CreateJobObject(nint jobAttributes, nint name);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(WindowsJobHandle job, int informationClass, ref WindowsJobExtendedLimitInformation information, uint informationLength);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(WindowsJobHandle job, SafeProcessHandle process);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
}
