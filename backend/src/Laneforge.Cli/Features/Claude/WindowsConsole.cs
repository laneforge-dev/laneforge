using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Laneforge.Cli.Features.Claude;

[SupportedOSPlatform("windows")]
internal static partial class WindowsConsole
{
    public const string InterruptCommand = "console-interrupt";

    private const uint CtrlCEvent = 0;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareReadWrite = 0x3;
    private const uint OpenExisting = 3;

    public static Modes CaptureModes() => new(ReadMode("CONIN$"), ReadMode("CONOUT$"));

    public static void Restore(Modes modes)
    {
        WriteMode("CONIN$", modes.Input);
        WriteMode("CONOUT$", modes.Output);
    }

    public static void EnableInterrupts() => SetConsoleCtrlHandler(0, false);

    public static bool SendInterrupt(int pid)
    {
        FreeConsole();
        return AttachConsole((uint)pid)
               && SetConsoleCtrlHandler(0, true)
               && GenerateConsoleCtrlEvent(CtrlCEvent, 0);
    }

    private static uint? ReadMode(string name)
    {
        using var handle = Open(name);
        return !handle.IsInvalid && GetConsoleMode(handle, out var mode) ? mode : null;
    }

    private static void WriteMode(string name, uint? mode)
    {
        if (mode is not { } value)
        {
            return;
        }

        using var handle = Open(name);
        if (!handle.IsInvalid)
        {
            SetConsoleMode(handle, value);
        }
    }

    private static SafeFileHandle Open(string name) =>
        CreateFile(name, GenericRead | GenericWrite, FileShareReadWrite, 0, OpenExisting, 0, 0);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    private static partial SafeFileHandle CreateFile(
        string name,
        uint access,
        uint share,
        nint security,
        uint creation,
        uint flags,
        nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetConsoleMode(SafeFileHandle handle, out uint mode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleMode(SafeFileHandle handle, uint mode);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(uint pid);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetConsoleCtrlHandler(nint handler, [MarshalAs(UnmanagedType.Bool)] bool add);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GenerateConsoleCtrlEvent(uint controlEvent, uint processGroupId);

    public sealed record Modes(uint? Input, uint? Output);
}
